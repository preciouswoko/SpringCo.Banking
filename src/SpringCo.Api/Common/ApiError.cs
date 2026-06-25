namespace SpringCo.Api.Common;

/// <summary>Standardized error envelope returned for every non-2xx response.</summary>
public sealed class ApiError
{
    public bool Success => false;
    public string Code { get; init; } = "ERROR";
    public string Message { get; init; } = "An error occurred.";
    public string CorrelationId { get; init; } = Guid.NewGuid().ToString();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public IDictionary<string, string[]>? Errors { get; init; }
}
