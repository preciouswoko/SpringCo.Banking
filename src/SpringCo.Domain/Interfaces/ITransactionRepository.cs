using SpringCo.Domain.Entities;

namespace SpringCo.Domain.Interfaces;

public interface ITransactionRepository : IRepository<Transaction>
{
    Task<IReadOnlyList<Transaction>> GetHistoryAsync(
        Guid accountId, int page, int pageSize, CancellationToken ct = default);
}
