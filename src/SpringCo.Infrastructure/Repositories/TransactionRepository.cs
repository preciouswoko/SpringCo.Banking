using Microsoft.EntityFrameworkCore;
using SpringCo.Domain.Entities;
using SpringCo.Domain.Interfaces;
using SpringCo.Infrastructure.Persistence;

namespace SpringCo.Infrastructure.Repositories;

public sealed class TransactionRepository : Repository<Transaction>, ITransactionRepository
{
    public TransactionRepository(AppDbContext db) : base(db) { }

    public async Task<IReadOnlyList<Transaction>> GetHistoryAsync(
        Guid accountId, int page, int pageSize, CancellationToken ct = default) =>
        await Set.AsNoTracking()
            .Where(t => t.AccountId == accountId)
            .OrderByDescending(t => t.CreatedDate)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);
}
