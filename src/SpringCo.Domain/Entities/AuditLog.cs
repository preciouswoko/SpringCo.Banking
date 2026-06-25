using SpringCo.Domain.Common;

namespace SpringCo.Domain.Entities;

public class AuditLog : AuditableEntity
{
    public string EntityName { get; set; } = null!;
    public string EntityId { get; set; } = null!;
    public string Action { get; set; } = null!;      
    public string PerformedBy { get; set; } = null!;
    public string? BeforeValue { get; set; }
    public string? AfterValue { get; set; }
    public string? IpAddress { get; set; }
    public string? CorrelationId { get; set; }
}
