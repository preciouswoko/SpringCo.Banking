using SpringCo.Application.DTOs;
using SpringCo.Application.Interfaces;
using SpringCo.Domain.Enums;
using SpringCo.Domain.Interfaces;

namespace SpringCo.Application.Services;

public sealed class RelationshipService : IRelationshipService
{
    private readonly IUnitOfWork _uow;

    public RelationshipService(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<CustomerRelationshipSummary>> GetAllRelationshipsAsync(CancellationToken ct = default)
    {
        var customers = await _uow.Customers.GetAllWithAccountsAsync(ct);
        return customers
            .Select(c => new CustomerRelationshipSummary(
                c.Id,
                c.FullName,
                c.Accounts.Count,
                c.Accounts.Sum(a => a.Balance),
                TotalInterestEarned: 0m)) 
            .ToList();
    }

    public async Task<IReadOnlyList<CustomerRelationshipSummary>> GetCustomersByAccountTypeAsync(
        AccountType accountType, CancellationToken ct = default)
    {
        var ids = (await _uow.Accounts.GetCustomerIdsByAccountTypeAsync(accountType, ct)).ToHashSet();
        var customers = await _uow.Customers.GetAllWithAccountsAsync(ct);
        return customers
            .Where(c => ids.Contains(c.Id))
            .Select(c => new CustomerRelationshipSummary(
                c.Id, c.FullName, c.Accounts.Count, c.Accounts.Sum(a => a.Balance), 0m))
            .ToList();
    }

    public async Task<IReadOnlyList<AccountRelationshipSummary>> GetAccountsForCustomerAsync(
        Guid customerId, CancellationToken ct = default)
    {
        var accounts = await _uow.Accounts.GetForCustomerAsync(customerId, ct);
        return accounts
            .Select(a => new AccountRelationshipSummary(
                a.Id, a.AccountNumber, a.AccountType, a.Balance, a.Transactions.Count))
            .ToList();
    }

    public async Task<IReadOnlyList<AccountRelationshipSummary>> GetAccountsWithoutCustomerAsync(CancellationToken ct = default)
    {
        var accounts = await _uow.Accounts.GetOrphanedAsync(ct);
        return accounts
            .Select(a => new AccountRelationshipSummary(
                a.Id, a.AccountNumber, a.AccountType, a.Balance, a.Transactions.Count))
            .ToList();
    }

    public async Task<IReadOnlyList<ZeroBalanceCustomerRow>> GetZeroBalanceCustomersAsync(CancellationToken ct = default)
    {
        var customers = await _uow.Customers.GetAllWithAccountsAsync(ct);
    
        return customers
            .Where(c => c.Accounts.Sum(a => a.Balance) == 0m)
            .Select(c => new ZeroBalanceCustomerRow(c.Id, c.FullName, c.Email))
            .ToList();
    }
}