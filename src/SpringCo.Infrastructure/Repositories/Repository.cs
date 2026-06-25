using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SpringCo.Domain.Common;
using SpringCo.Domain.Interfaces;
using SpringCo.Infrastructure.Persistence;

namespace SpringCo.Infrastructure.Repositories;

public class Repository<T> : IRepository<T> where T : AuditableEntity
{
    protected readonly AppDbContext Db;
    protected DbSet<T> Set => Db.Set<T>();

    public Repository(AppDbContext db) => Db = db;

    public Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<IReadOnlyList<T>> ListAsync(
        Expression<Func<T, bool>>? predicate = null,
        int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        IQueryable<T> q = Set.AsNoTracking();
        if (predicate is not null) q = q.Where(predicate);
        return await q.OrderByDescending(e => e.CreatedDate)
                      .Skip((page - 1) * pageSize).Take(pageSize)
                      .ToListAsync(ct);
    }

    public Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default) =>
        predicate is null ? Set.CountAsync(ct) : Set.CountAsync(predicate, ct);

    public async Task AddAsync(T entity, CancellationToken ct = default) => await Set.AddAsync(entity, ct);
    public void Update(T entity) => Set.Update(entity);
    public void Remove(T entity) => Set.Remove(entity);
}
