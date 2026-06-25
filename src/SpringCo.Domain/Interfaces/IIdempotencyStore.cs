using SpringCo.Domain.Entities;

namespace SpringCo.Domain.Interfaces;

public interface IIdempotencyStore
{
    Task<IdempotencyRecord?> GetAsync(string key, CancellationToken ct = default);
    Task SaveAsync(IdempotencyRecord record, CancellationToken ct = default);
}
