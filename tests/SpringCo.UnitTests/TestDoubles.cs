using SpringCo.Application.Interfaces;
using SpringCo.Domain.Entities;
using SpringCo.Domain.Enums;
using SpringCo.Domain.Interfaces;
using System.Linq.Expressions;

namespace SpringCo.UnitTests;

public sealed class FakeCurrentUser : ICurrentUser
{
    public string UserId => "test-user";
    public string? IpAddress => "127.0.0.1";
    public string? CorrelationId => "test-corr";
}

public sealed class FakeAccountNumberGenerator : IAccountNumberGenerator
{
    private int _n = 1;
    public Task<string> GenerateAsync(AccountType type, CancellationToken ct = default)
        => Task.FromResult($"10{1000000 + _n++:D8}");
}

public sealed class InMemoryIdempotencyStore : IIdempotencyStore
{
    private readonly Dictionary<string, IdempotencyRecord> _store = new();
    public Task<IdempotencyRecord?> GetAsync(string key, CancellationToken ct = default)
        => Task.FromResult(_store.TryGetValue(key, out var r) ? r : null);
    public Task SaveAsync(IdempotencyRecord record, CancellationToken ct = default)
    {
        _store[record.Key] = record;
        return Task.CompletedTask;
    }
}
public sealed class NoOpCacheService : ICacheService
{
    public Task<T?> GetAsync<T>(string key) => Task.FromResult<T?>(default);

    public async Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? ttl = null)
        => await factory();

    public void Remove(string key) { }
}
