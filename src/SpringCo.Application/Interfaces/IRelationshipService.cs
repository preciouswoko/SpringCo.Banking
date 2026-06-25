using SpringCo.Application.DTOs;

namespace SpringCo.Application.Interfaces;


public interface IRelationshipService
{
    Task<IReadOnlyList<CustomerRelationshipSummary>> GetAllRelationshipsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<CustomerRelationshipSummary>> GetCustomersByAccountTypeAsync(
        Domain.Enums.AccountType accountType, CancellationToken ct = default);

    Task<IReadOnlyList<AccountRelationshipSummary>> GetAccountsForCustomerAsync(
        Guid customerId, CancellationToken ct = default);

    
    Task<IReadOnlyList<AccountRelationshipSummary>> GetAccountsWithoutCustomerAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ZeroBalanceCustomerRow>> GetZeroBalanceCustomersAsync(CancellationToken ct = default);
}