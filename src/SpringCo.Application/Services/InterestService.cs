using SpringCo.Application.Common;
using SpringCo.Application.DTOs;
using SpringCo.Application.Interfaces;
using SpringCo.Domain.Entities;
using SpringCo.Domain.Interfaces;

namespace SpringCo.Application.Services;


public sealed class InterestService : IInterestService
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUser _user;

    public InterestService(IUnitOfWork uow, ICurrentUser user)
    {
        _uow = uow;
        _user = user;
    }

    public async Task<Result<InterestResultDto>> CalculateForAccountAsync(Guid accountId, CancellationToken ct = default)
    {
        var account = await _uow.Accounts.GetByIdAsync(accountId, ct);
        if (account is null) return Result<InterestResultDto>.Fail("NOT_FOUND", "Account not found.");
        if (!account.QualifiesForInterest())
            return Result<InterestResultDto>.Fail("NOT_ELIGIBLE", "Account does not meet the minimum balance for interest.");

        var dto = await ComputeAndPersist(account, ct);
        await _uow.SaveChangesAsync(ct);
        return Result<InterestResultDto>.Ok(dto);
    }

    public async Task<Result<IReadOnlyList<InterestResultDto>>> CalculateForCustomerAsync(Guid customerId, CancellationToken ct = default)
    {
        var customer = await _uow.Customers.GetWithAccountsAsync(customerId, ct);
        if (customer is null) return Result<IReadOnlyList<InterestResultDto>>.Fail("NOT_FOUND", "Customer not found.");

        var results = new List<InterestResultDto>();
        foreach (var account in customer.Accounts.Where(a => a.QualifiesForInterest()))
            results.Add(await ComputeAndPersist(account, ct));

        await _uow.SaveChangesAsync(ct);
        return Result<IReadOnlyList<InterestResultDto>>.Ok(results);
    }

    public async Task<Result<IReadOnlyList<InterestResultDto>>> CalculateAllAsync(CancellationToken ct = default)
    {
        var accounts = await _uow.Accounts.ListAsync(a => a.Balance >= 20000m, 1, int.MaxValue, ct);
        var results = new List<InterestResultDto>();
        foreach (var account in accounts.Where(a => a.QualifiesForInterest()))
            results.Add(await ComputeAndPersist(account, ct));

        await _uow.SaveChangesAsync(ct);
        return Result<IReadOnlyList<InterestResultDto>>.Ok(results);
    }

    private async Task<InterestResultDto> ComputeAndPersist(Account account, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var periodStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var monthly = decimal.Round(account.Balance * account.InterestRate / 12m, 2, MidpointRounding.ToEven);

        var record = new InterestCalculation
        {
            AccountId = account.Id,
            PrincipalBalance = account.Balance,
            AnnualRate = account.InterestRate,
            InterestAmount = monthly,
            PeriodStart = periodStart,
            PeriodEnd = now,
            CreatedBy = _user.UserId
        };
        await _uow.InterestCalculations.AddAsync(record, ct);

        return new InterestResultDto(account.Id, account.AccountNumber, account.Balance,
            account.InterestRate, monthly, periodStart, now);
    }
}
