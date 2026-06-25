namespace SpringCo.Application.Interfaces;

/// <summary>Abstraction over the authenticated principal for audit stamping.</summary>
public interface ICurrentUser
{
    string UserId { get; }
    string? IpAddress { get; }
    string? CorrelationId { get; }
}
