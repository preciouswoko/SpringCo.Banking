using SpringCo.Domain.Common;

namespace SpringCo.Domain.Entities;

public class InterestCalculation : AuditableEntity
{
    public Guid AccountId { get; set; }
    public Account Account { get; set; } = null!;

    public decimal PrincipalBalance { get; set; }
    public decimal AnnualRate { get; set; }
    public decimal InterestAmount { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
}
