using Microsoft.EntityFrameworkCore;
using SpringCo.Domain.Entities;
using SpringCo.Domain.Interfaces;
using SpringCo.Infrastructure.Persistence;

namespace SpringCo.Infrastructure.Repositories;

public sealed class AccountRepository : Repository<Account>, IAccountRepository
{
    public AccountRepository(AppDbContext db) : base(db) { }

    public Task<Account?> GetByNumberAsync(string accountNumber, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(a => a.AccountNumber == accountNumber, ct);

    public Task<int> CountForCustomerAsync(Guid customerId, CancellationToken ct = default) =>
        Set.CountAsync(a => a.CustomerId == customerId, ct);

    public Task<bool> AccountNumberExistsAsync(string accountNumber, CancellationToken ct = default) =>
        Set.AnyAsync(a => a.AccountNumber == accountNumber, ct);

   
    public async Task<Account?> GetForUpdateAsync(Guid id, CancellationToken ct = default)
    {
        return await Set
            .FromSqlInterpolated($"SELECT * FROM Accounts WHERE Id = {id} FOR UPDATE")
            .AsTracking()
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<Account>> GetForCustomerAsync(Guid customerId, CancellationToken ct = default) =>
        await Set.AsNoTracking()
            .Include(a => a.Transactions)
            .Where(a => a.CustomerId == customerId)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Account>> GetOrphanedAsync(CancellationToken ct = default)
    {
        
        return await Set.AsNoTracking()
            .IgnoreQueryFilters()
            .Include(a => a.Customer)
            .Include(a => a.Transactions)
            .Where(a => !a.IsDeleted && a.Customer.IsDeleted)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Guid>> GetCustomerIdsByAccountTypeAsync(
        Domain.Enums.AccountType accountType, CancellationToken ct = default) =>
        await Set.AsNoTracking()
            .Where(a => a.AccountType == accountType)
            .Select(a => a.CustomerId)
            .Distinct()
            .ToListAsync(ct);
}