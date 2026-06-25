using Microsoft.EntityFrameworkCore;
using SpringCo.Application.Interfaces;
using SpringCo.Domain.Common;
using SpringCo.Domain.Entities;
using System.Reflection.Emit;

namespace SpringCo.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    private readonly ICurrentUser? _user;

    public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser? user = null)
        : base(options) => _user = user;

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<InterestCalculation> InterestCalculations => Set<InterestCalculation>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ErrorLog> ErrorLogs => Set<ErrorLog>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        b.Entity<Customer>().HasQueryFilter(c => !c.IsDeleted);
        b.Entity<Account>().HasQueryFilter(a => !a.IsDeleted);
        b.Entity<Transaction>().HasQueryFilter(t => !t.Account.IsDeleted);
    }

    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        StampAudit();
        return base.SaveChangesAsync(ct);
    }

    private void StampAudit()
    {
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedDate = DateTime.UtcNow;
                    entry.Entity.CreatedBy = _user?.UserId ?? entry.Entity.CreatedBy;
                    break;
                case EntityState.Modified:
                    entry.Entity.ModifiedDate = DateTime.UtcNow;
                    entry.Entity.ModifiedBy = _user?.UserId ?? entry.Entity.ModifiedBy;
                    break;
            }
        }
    }
}
