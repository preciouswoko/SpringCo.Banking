using SpringCo.Application.Common;
using SpringCo.Application.DTOs;
using SpringCo.Application.Interfaces;
using SpringCo.Application.Mapping;
using SpringCo.Domain.Entities;
using SpringCo.Domain.Enums;
using SpringCo.Domain.Exceptions;
using SpringCo.Domain.Interfaces;

namespace SpringCo.Application.Services;

public sealed class AccountService : IAccountService
{
    private const int MaxAccountsPerCustomer = 5;

    private readonly IUnitOfWork _uow;
    private readonly IAccountNumberGenerator _accountNumbers;
    private readonly ICurrentUser _user;
    private readonly ICacheService _cache;

    public AccountService(IUnitOfWork uow, IAccountNumberGenerator accountNumbers, ICurrentUser user, ICacheService cache)
    {
        _uow = uow;
        _accountNumbers = accountNumbers;
        _user = user;
        _cache = cache;
    }

    public async Task<Result<AccountResponse>> CreateAsync(CreateAccountRequest request, CancellationToken ct = default)
    {
        var customer = await _uow.Customers.GetByIdAsync(request.CustomerId, ct);
        if (customer is null) return Result<AccountResponse>.Fail("NOT_FOUND", "Customer not found.");

        var count = await _uow.Accounts.CountForCustomerAsync(request.CustomerId, ct);
        if (count >= MaxAccountsPerCustomer)
            throw new AccountLimitExceededException();

        var account = new Account
        {
            AccountNumber = await _accountNumbers.GenerateAsync(request.AccountType, ct),
            AccountType = request.AccountType,
            CustomerId = request.CustomerId,
            CreatedBy = _user.UserId
        };
        await _uow.Accounts.AddAsync(account, ct);
        await _uow.SaveChangesAsync(ct);
        return Result<AccountResponse>.Ok(account.ToResponse());
    }

    public async Task<Result<AccountResponse>> GetAsync(Guid id, CancellationToken ct = default)
    {
        var account = await _uow.Accounts.GetByIdAsync(id, ct);
        return account is null
            ? Result<AccountResponse>.Fail("NOT_FOUND", "Account not found.")
            : Result<AccountResponse>.Ok(account.ToResponse());
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var account = await _uow.Accounts.GetByIdAsync(id, ct);
        if (account is null) return Result.Fail("NOT_FOUND", "Account not found.");
        if (account.Balance > 0) return Result.Fail("ACCOUNT_HAS_FUNDS", "Cannot delete a funded account.");

        account.IsDeleted = true;
        account.DeletedDate = DateTime.UtcNow;
        account.DeletedBy = _user.UserId;
        _uow.Accounts.Update(account);
        await _uow.SaveChangesAsync(ct);

        return Result.Ok("Account deleted.");
    }

    public async Task<PagedResult<AccountResponse>> ListAsync(AccountFilter filter, CancellationToken ct = default)
    {
        var items = await _uow.Accounts.ListAsync(
            a => (filter.AccountType == null || a.AccountType == filter.AccountType)
                 && (filter.CustomerId == null || a.CustomerId == filter.CustomerId),
            filter.Page, filter.PageSize, ct);
        var total = await _uow.Accounts.CountAsync(
            a => (filter.AccountType == null || a.AccountType == filter.AccountType)
                 && (filter.CustomerId == null || a.CustomerId == filter.CustomerId), ct);
        return new PagedResult<AccountResponse>
        {
            Items = items.Select(a => a.ToResponse()).ToList(),
            Page = filter.Page, PageSize = filter.PageSize, TotalCount = total
        };
    }
    public async Task<Result<AccountTypeCatalog>> GetAccountTypesAsync(CancellationToken ct = default)
    {
        var catalog = await _cache.GetOrCreateAsync(
            CacheKeys.AccountTypes(),
            () =>
            {
                var types = Enum.GetValues<AccountType>()
                    .Select(t => new AccountTypeInfo(
                        Name: t.ToString(),
                        Rank: (int)t,
                        AnnualInterestRate: Account.RateFor(t)))
                    .OrderByDescending(t => t.Rank)   
                    .ToList();

                var catalog = new AccountTypeCatalog(
                    Types: types);
                  //,  HighestRanked: types.First());    

                return Task.FromResult(catalog);
            },
            TimeSpan.FromHours(12)); 

        return Result<AccountTypeCatalog>.Ok(catalog);
    }
}
