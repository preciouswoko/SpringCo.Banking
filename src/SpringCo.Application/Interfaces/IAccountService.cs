using SpringCo.Application.Common;
using SpringCo.Application.DTOs;

namespace SpringCo.Application.Interfaces;

public interface IAccountService
{
    Task<Result<AccountResponse>> CreateAsync(CreateAccountRequest request, CancellationToken ct = default);
    Task<Result<AccountResponse>> GetAsync(Guid id, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<AccountResponse>> ListAsync(AccountFilter filter, CancellationToken ct = default);
    Task<Result<AccountTypeCatalog>> GetAccountTypesAsync(CancellationToken ct = default);
}
