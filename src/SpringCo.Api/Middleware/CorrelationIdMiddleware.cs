using Serilog.Context;

namespace SpringCo.Api.Middleware;

public sealed class CorrelationIdMiddleware
{
    private const string Header = "X-Correlation-Id";
    private readonly RequestDelegate _next;
    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var id = context.Request.Headers.TryGetValue(Header, out var existing)
            ? existing.ToString()
            : Guid.NewGuid().ToString();

        context.Items["CorrelationId"] = id;
        context.Response.Headers[Header] = id;

        using (LogContext.PushProperty("CorrelationId", id))
            await _next(context);
    }
}
