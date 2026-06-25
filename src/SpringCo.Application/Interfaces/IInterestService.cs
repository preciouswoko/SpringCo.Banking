using SpringCo.Application.Common;
using SpringCo.Application.DTOs;

namespace SpringCo.Application.Interfaces;

public interface IInterestService
{
    Task<Result<InterestResultDto>> CalculateForAccountAsync(Guid accountId, CancellationToken ct = default);
    Task<Result<IReadOnlyList<InterestResultDto>>> CalculateForCustomerAsync(Guid customerId, CancellationToken ct = default);
    Task<Result<IReadOnlyList<InterestResultDto>>> CalculateAllAsync(CancellationToken ct = default);
}
