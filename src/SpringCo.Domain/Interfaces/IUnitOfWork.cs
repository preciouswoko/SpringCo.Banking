namespace SpringCo.Domain.Interfaces;

public interface IUnitOfWork : IDisposable
{
    ICustomerRepository Customers { get; }
    IAccountRepository Accounts { get; }
    ITransactionRepository Transactions { get; }
    IRepository<Entities.InterestCalculation> InterestCalculations { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);

    /// <summary>Executes work inside a serializable EF Core transaction with rollback on failure.</summary>
    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> action, CancellationToken ct = default);
}
