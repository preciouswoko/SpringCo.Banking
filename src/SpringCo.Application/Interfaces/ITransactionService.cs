using SpringCo.Application.Common;
using SpringCo.Application.DTOs;

namespace SpringCo.Application.Interfaces;

public interface ITransactionService
{
    Task<Result<TransactionResponse>> FundAsync(FundRequest request, string idempotencyKey, CancellationToken ct = default);
    Task<Result<TransactionResponse>> WithdrawAsync(WithdrawRequest request, string idempotencyKey, CancellationToken ct = default);
    Task<Result<TransactionResponse>> TransferAsync(TransferRequest request, string idempotencyKey, CancellationToken ct = default);
    Task<PagedResult<TransactionResponse>> GetHistoryAsync(TransactionFilter filter, CancellationToken ct = default);
}
