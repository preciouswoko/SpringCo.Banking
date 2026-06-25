using SpringCo.Domain.Common;

namespace SpringCo.Domain.Entities;

public class ErrorLog : AuditableEntity
{
    public string Code { get; set; } = null!;
    public string Message { get; set; } = null!;
    public string? StackTrace { get; set; }
    public string? CorrelationId { get; set; }
    public int? StatusCode { get; set; }
    public string? Path { get; set; }
}
