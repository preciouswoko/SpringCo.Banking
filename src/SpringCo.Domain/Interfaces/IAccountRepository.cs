using SpringCo.Domain.Entities;
using SpringCo.Domain.Enums;

namespace SpringCo.Domain.Interfaces;

public interface IAccountRepository : IRepository<Account>
{
    Task<Account?> GetByNumberAsync(string accountNumber, CancellationToken ct = default);
    Task<int> CountForCustomerAsync(Guid customerId, CancellationToken ct = default);
    Task<bool> AccountNumberExistsAsync(string accountNumber, CancellationToken ct = default);

    /// <summary>
    /// Loads an account with a pessimistic row lock (SELECT ... FOR UPDATE) for
    /// money movement. Ordered locking by the caller prevents deadlocks.
    /// </summary>
    Task<Account?> GetForUpdateAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Account>> GetOrphanedAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> GetCustomerIdsByAccountTypeAsync(AccountType accountType, CancellationToken ct = default);
    Task<IReadOnlyList<Account>> GetForCustomerAsync(Guid customerId, CancellationToken ct = default);
}
