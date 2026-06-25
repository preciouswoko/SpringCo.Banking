using SpringCo.Domain.Entities;

namespace SpringCo.Domain.Interfaces;

public interface ICustomerRepository : IRepository<Customer>
{
    Task<Customer?> GetWithAccountsAsync(Guid id, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
    Task<bool> PhoneExistsAsync(string phone, CancellationToken ct = default);
    Task<IReadOnlyList<Customer>> GetAllWithAccountsAsync(CancellationToken ct = default);
}
