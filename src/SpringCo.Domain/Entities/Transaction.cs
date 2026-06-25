using SpringCo.Domain.Common;
using SpringCo.Domain.Enums;

namespace SpringCo.Domain.Entities;

public class Transaction : AuditableEntity
{
    public string Reference { get; set; } = null!;
    public TransactionType Type { get; set; }
    public TransactionStatus Status { get; set; } = TransactionStatus.Pending;

    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }

    public Guid AccountId { get; set; }
    public Account Account { get; set; } = null!;

    public Guid? CounterpartyAccountId { get; set; }

    public string? Narration { get; set; }

    public string? IdempotencyKey { get; set; }
}
