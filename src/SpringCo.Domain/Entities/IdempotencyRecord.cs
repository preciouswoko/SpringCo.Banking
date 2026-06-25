using SpringCo.Domain.Common;

namespace SpringCo.Domain.Entities;


public class IdempotencyRecord : AuditableEntity
{
    public string Key { get; set; } = null!;
    public string RequestHash { get; set; } = null!;
    public int StatusCode { get; set; }
    public string ResponseBody { get; set; } = null!;
    public string Status { get; set; } = "Completed";
}
