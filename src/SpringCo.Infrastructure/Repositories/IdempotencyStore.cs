using Microsoft.EntityFrameworkCore;
using SpringCo.Domain.Entities;
using SpringCo.Domain.Interfaces;
using SpringCo.Infrastructure.Persistence;

namespace SpringCo.Infrastructure.Repositories;

public sealed class IdempotencyStore : IIdempotencyStore
{
    private readonly AppDbContext _db;
    public IdempotencyStore(AppDbContext db) => _db = db;

    public Task<IdempotencyRecord?> GetAsync(string key, CancellationToken ct = default) =>
        _db.IdempotencyRecords.AsNoTracking().FirstOrDefaultAsync(r => r.Key == key, ct);

    public async Task SaveAsync(IdempotencyRecord record, CancellationToken ct = default)
    {
        _db.IdempotencyRecords.Add(record);
        await _db.SaveChangesAsync(ct);
    }
}
