using SpringCo.Application.Common;
using SpringCo.Application.DTOs;

namespace SpringCo.Application.Interfaces;

public interface ICustomerService
{
    Task<Result<CustomerResponse>> CreateAsync(CreateCustomerRequest request, CancellationToken ct = default);
    Task<Result<CustomerResponse>> GetAsync(Guid id, CancellationToken ct = default);
    Task<Result<CustomerResponse>> UpdateAsync(Guid id, UpdateCustomerRequest request, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<CustomerResponse>> ListAsync(CustomerFilter filter, CancellationToken ct = default);
}
