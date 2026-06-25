using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SpringCo.Domain.Common;
using SpringCo.Domain.Entities;
using SpringCo.Domain.Interfaces;

namespace SpringCo.UnitTests;

public sealed class TestDbContext : DbContext
{
    public TestDbContext(DbContextOptions<TestDbContext> options) : base(options) { }
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<InterestCalculation> InterestCalculations => Set<InterestCalculation>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Account>().Ignore(a => a.RowVersion);
        b.Entity<Customer>().Ignore(c => c.RowVersion);
        b.Entity<Transaction>().Ignore(t => t.RowVersion);
        b.Entity<InterestCalculation>().Ignore(i => i.RowVersion);
    }
}

public class TestRepository<T> : IRepository<T> where T : AuditableEntity
{
    private readonly TestDbContext _db;
    public TestRepository(TestDbContext db) => _db = db;
    public Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.Set<T>().FirstOrDefaultAsync(e => e.Id == id, ct);
    public async Task<IReadOnlyList<T>> ListAsync(Expression<Func<T, bool>>? p = null,
        int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        IQueryable<T> q = _db.Set<T>();
        if (p is not null) q = q.Where(p);
        return await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
    }
    public Task<int> CountAsync(Expression<Func<T, bool>>? p = null, CancellationToken ct = default)
        => p is null ? _db.Set<T>().CountAsync(ct) : _db.Set<T>().CountAsync(p, ct);
    public async Task AddAsync(T e, CancellationToken ct = default) => await _db.Set<T>().AddAsync(e, ct);
    public void Update(T e) => _db.Set<T>().Update(e);
    public void Remove(T e) => _db.Set<T>().Remove(e);
}

public sealed class TestAccountRepository : TestRepository<Account>, IAccountRepository
{
    private readonly TestDbContext _db;
    public TestAccountRepository(TestDbContext db) : base(db) => _db = db;
    public Task<Account?> GetByNumberAsync(string n, CancellationToken ct = default)
        => _db.Accounts.FirstOrDefaultAsync(a => a.AccountNumber == n, ct);
    public Task<int> CountForCustomerAsync(Guid id, CancellationToken ct = default)
        => _db.Accounts.CountAsync(a => a.CustomerId == id, ct);
    public Task<bool> AccountNumberExistsAsync(string n, CancellationToken ct = default)
        => _db.Accounts.AnyAsync(a => a.AccountNumber == n, ct);
    public Task<Account?> GetForUpdateAsync(Guid id, CancellationToken ct = default)
        => _db.Accounts.FirstOrDefaultAsync(a => a.Id == id, ct);
}

public sealed class TestCustomerRepository : TestRepository<Customer>, ICustomerRepository
{
    private readonly TestDbContext _db;
    public TestCustomerRepository(TestDbContext db) : base(db) => _db = db;
    public Task<Customer?> GetWithAccountsAsync(Guid id, CancellationToken ct = default)
        => _db.Customers.Include(c => c.Accounts).FirstOrDefaultAsync(c => c.Id == id, ct);
    public Task<bool> EmailExistsAsync(string e, CancellationToken ct = default)
        => _db.Customers.AnyAsync(c => c.Email == e.Trim().ToLower(), ct);
    public Task<bool> PhoneExistsAsync(string p, CancellationToken ct = default)
        => _db.Customers.AnyAsync(c => c.PhoneNumber == p, ct);
}

public sealed class TestTransactionRepository : TestRepository<Transaction>, ITransactionRepository
{
    private readonly TestDbContext _db;
    public TestTransactionRepository(TestDbContext db) : base(db) => _db = db;
    public async Task<IReadOnlyList<Transaction>> GetHistoryAsync(Guid accountId,
        int page, int pageSize, CancellationToken ct = default)
        => await _db.Transactions.Where(t => t.AccountId == accountId)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
}

public sealed class TestUnitOfWork : IUnitOfWork
{
    private readonly TestDbContext _db;
    public ICustomerRepository Customers { get; }
    public IAccountRepository Accounts { get; }
    public ITransactionRepository Transactions { get; }
    public IRepository<InterestCalculation> InterestCalculations { get; }

    public TestUnitOfWork(TestDbContext db)
    {
        _db = db;
        Customers = new TestCustomerRepository(db);
        Accounts = new TestAccountRepository(db);
        Transactions = new TestTransactionRepository(db);
        InterestCalculations = new TestRepository<InterestCalculation>(db);
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> action, CancellationToken ct = default)
    {
        var result = await action(ct);
        await _db.SaveChangesAsync(ct);
        return result;
    }

    public void Dispose() => _db.Dispose();
}
