using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Polly;
using Polly.Retry;
using SpringCo.Domain.Entities;
using SpringCo.Domain.Interfaces;
using SpringCo.Infrastructure.Repositories;

namespace SpringCo.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;
    private readonly AsyncRetryPolicy _deadlockRetry;

    public ICustomerRepository Customers { get; }
    public IAccountRepository Accounts { get; }
    public ITransactionRepository Transactions { get; }
    public IRepository<InterestCalculation> InterestCalculations { get; }

    public UnitOfWork(AppDbContext db)
    {
        _db = db;
        Customers = new CustomerRepository(db);
        Accounts = new AccountRepository(db);
        Transactions = new TransactionRepository(db);
        InterestCalculations = new Repository<InterestCalculation>(db);

        _deadlockRetry = Policy
            .Handle<DbUpdateException>(IsTransient)
            .Or<DbUpdateConcurrencyException>()
            .WaitAndRetryAsync(3, attempt => TimeSpan.FromMilliseconds(100 * attempt));
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> action, CancellationToken ct = default)
    {
        var strategy = _db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
            await _deadlockRetry.ExecuteAsync(async () =>
            {
                await using IDbContextTransaction tx =
                    await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
                try
                {
                    var result = await action(ct);
                    await _db.SaveChangesAsync(ct);
                    await tx.CommitAsync(ct);
                    return result;
                }
                catch
                {
                    await tx.RollbackAsync(ct);
                    throw;
                }
            }));
    }

    private static bool IsTransient(DbUpdateException ex)
    {
        var msg = ex.InnerException?.Message ?? ex.Message;
        return msg.Contains("1213") || msg.Contains("deadlock", StringComparison.OrdinalIgnoreCase)
            || msg.Contains("1205") || msg.Contains("lock wait timeout", StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose() => _db.Dispose();
}
