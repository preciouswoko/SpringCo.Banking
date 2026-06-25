using Microsoft.Extensions.Logging;
using SpringCo.Application.Common;
using SpringCo.Application.DTOs;
using SpringCo.Application.Interfaces;
using SpringCo.Application.Mapping;
using SpringCo.Domain.Entities;
using SpringCo.Domain.Enums;
using SpringCo.Domain.Interfaces;

namespace SpringCo.Application.Services;

public sealed class CustomerService : ICustomerService
{
    private readonly IUnitOfWork _uow;
    private readonly IAccountNumberGenerator _accountNumbers;
    private readonly ICurrentUser _user;
    private readonly ICacheService _cache;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(
        IUnitOfWork uow,
        IAccountNumberGenerator accountNumbers,
        ICurrentUser user,
        ICacheService cache,
        ILogger<CustomerService> logger)
    {
        _uow = uow;
        _accountNumbers = accountNumbers;
        _user = user;
        _cache = cache;
        _logger = logger;
    }

    public async Task<Result<CustomerResponse>> CreateAsync(CreateCustomerRequest request, CancellationToken ct = default)
    {
        if (await _uow.Customers.EmailExistsAsync(request.Email, ct))
            return Result<CustomerResponse>.Fail("EMAIL_TAKEN", "Email is already registered.");
        if (await _uow.Customers.PhoneExistsAsync(request.PhoneNumber, ct))
            return Result<CustomerResponse>.Fail("PHONE_TAKEN", "Phone number is already registered.");

        var customer = await _uow.ExecuteInTransactionAsync(async token =>
        {
            var c = new Customer
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = request.Email.Trim().ToLowerInvariant(),
                PhoneNumber = request.PhoneNumber,
                Bvn = request.Bvn,
                CreatedBy = _user.UserId
            };
            await _uow.Customers.AddAsync(c, token);

            var flex = new Account
            {
                AccountNumber = await _accountNumbers.GenerateAsync(AccountType.Flex, token),
                AccountType = AccountType.Flex,
                CustomerId = c.Id,
                CreatedBy = _user.UserId
            };
           // await _uow.Accounts.AddAsync(flex, token);
            c.Accounts.Add(flex);

            await _uow.SaveChangesAsync(token);
            return c;
        }, ct);

        _logger.LogInformation("Customer {CustomerId} onboarded with auto FLEX account.", customer.Id);
        return Result<CustomerResponse>.Ok(customer.ToResponse());
    }

    public async Task<Result<CustomerResponse>> GetAsync(Guid id, CancellationToken ct = default)
    {
        var dto = await _cache.GetOrCreateAsync(
            CacheKeys.Customer(id),
            async () =>
            {
                var customer = await _uow.Customers.GetByIdAsync(id, ct);
                return customer?.ToResponse();
            },
            TimeSpan.FromMinutes(10));

        return dto is null
            ? Result<CustomerResponse>.Fail("NOT_FOUND", "Customer not found.")
            : Result<CustomerResponse>.Ok(dto);
    }

    public async Task<Result<CustomerResponse>> UpdateAsync(Guid id, UpdateCustomerRequest request, CancellationToken ct = default)
    {
        var customer = await _uow.Customers.GetByIdAsync(id, ct);
        if (customer is null) return Result<CustomerResponse>.Fail("NOT_FOUND", "Customer not found.");

        customer.FirstName = request.FirstName;
        customer.LastName = request.LastName;
        customer.PhoneNumber = request.PhoneNumber;
        customer.ModifiedBy = _user.UserId;
        customer.ModifiedDate = DateTime.UtcNow;

        _uow.Customers.Update(customer);
        await _uow.SaveChangesAsync(ct);

        _cache.Remove(CacheKeys.Customer(id)); 
        return Result<CustomerResponse>.Ok(customer.ToResponse());
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var customer = await _uow.Customers.GetWithAccountsAsync(id, ct);
        if (customer is null) return Result.Fail("NOT_FOUND", "Customer not found.");
        if (customer.Accounts.Any(a => a.Balance > 0))
            return Result.Fail("CUSTOMER_HAS_FUNDS", "Cannot delete a customer with funded accounts.");

        customer.IsDeleted = true;
        customer.DeletedDate = DateTime.UtcNow;
        customer.DeletedBy = _user.UserId;
        _uow.Customers.Update(customer);
        await _uow.SaveChangesAsync(ct);

        _cache.Remove(CacheKeys.Customer(id)); 
        return Result.Ok("Customer deleted.");
    }

    public async Task<PagedResult<CustomerResponse>> ListAsync(CustomerFilter filter, CancellationToken ct = default)
    {
        var total = await _uow.Customers.CountAsync(null, ct);
        var items = await _uow.Customers.ListAsync(null, filter.Page, filter.PageSize, ct);
        return new PagedResult<CustomerResponse>
        {
            Items = items.Select(c => c.ToResponse()).ToList(),
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalCount = total
        };
    }
}