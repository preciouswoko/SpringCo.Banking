using Microsoft.EntityFrameworkCore;
using SpringCo.Domain.Entities;
using SpringCo.Domain.Interfaces;
using SpringCo.Infrastructure.Persistence;

namespace SpringCo.Infrastructure.Repositories;

public sealed class CustomerRepository : Repository<Customer>, ICustomerRepository
{
    public CustomerRepository(AppDbContext db) : base(db) { }

    public Task<Customer?> GetWithAccountsAsync(Guid id, CancellationToken ct = default) =>
        Set.Include(c => c.Accounts).FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) =>
        Set.AnyAsync(c => c.Email == email.Trim().ToLower(), ct);

    public Task<bool> PhoneExistsAsync(string phone, CancellationToken ct = default) =>
        Set.AnyAsync(c => c.PhoneNumber == phone, ct);

    public async Task<IReadOnlyList<Customer>> GetAllWithAccountsAsync(CancellationToken ct = default) =>
        await Set.AsNoTracking().Include(c => c.Accounts).ToListAsync(ct);
}