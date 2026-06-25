using SpringCo.Application.Interfaces;

namespace SpringCo.Api.Auth;

public sealed class CurrentUser : ICurrentUser
{
    public CurrentUser(IHttpContextAccessor accessor)
    {
        var ctx = accessor.HttpContext;
        UserId = ctx?.Request.Headers["X-Client-Id"].FirstOrDefault() ?? "api-client";
        IpAddress = ctx?.Connection.RemoteIpAddress?.ToString();
        CorrelationId = ctx?.Items["CorrelationId"]?.ToString();
    }

    public string UserId { get; }
    public string? IpAddress { get; }
    public string? CorrelationId { get; }
}