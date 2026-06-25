using SpringCo.Application.Common;
using SpringCo.Domain.Enums;

namespace SpringCo.Application.DTOs;

public record FundRequest(Guid AccountId, decimal Amount, string? Narration);
public record WithdrawRequest(Guid AccountId, decimal Amount, string? Narration);
public record TransferRequest(Guid FromAccountId, Guid ToAccountId, decimal Amount, string? Narration);

public record TransactionResponse(
    Guid Id, string Reference, TransactionType Type, TransactionStatus Status,
    decimal Amount, decimal BalanceAfter, Guid AccountId,
    Guid? CounterpartyAccountId, string? Narration, DateTime CreatedDate);

public class TransactionFilter : PageQuery
{
    public Guid AccountId { get; set; }
}
