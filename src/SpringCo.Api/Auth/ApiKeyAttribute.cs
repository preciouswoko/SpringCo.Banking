using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SpringCo.Api.Common;

namespace SpringCo.Api.Auth;

/// <summary>
/// Requires a valid API key in the "X-Api-Key" header. Apply to controllers
/// or actions. Use <see cref="AllowAnonymousApiAttribute"/> to opt an action out.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class ApiKeyAttribute : Attribute, IAsyncAuthorizationFilter
{
    public const string HeaderName = "X-Api-Key";

    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        // honour an explicit opt-out on the action
        var endpoint = context.HttpContext.GetEndpoint();
        if (endpoint?.Metadata.GetMetadata<AllowAnonymousApiAttribute>() is not null)
            return Task.CompletedTask;

        var configured = context.HttpContext.RequestServices
            .GetRequiredService<IConfiguration>()["ApiKey"];

        if (string.IsNullOrWhiteSpace(configured))
        {
            // misconfiguration: fail closed
            context.Result = Problem(context, 500, "API_KEY_NOT_CONFIGURED",
                "Server API key is not configured.");
            return Task.CompletedTask;
        }

        if (!context.HttpContext.Request.Headers.TryGetValue(HeaderName, out var provided)
            || string.IsNullOrWhiteSpace(provided))
        {
            context.Result = Problem(context, 401, "API_KEY_MISSING",
                $"Missing '{HeaderName}' header.");
            return Task.CompletedTask;
        }

        // constant-time comparison to avoid timing attacks
        if (!FixedTimeEquals(provided!, configured))
        {
            context.Result = Problem(context, 401, "API_KEY_INVALID",
                "Invalid API key.");
            return Task.CompletedTask;
        }

        return Task.CompletedTask;
    }

    private static bool FixedTimeEquals(string a, string b)
    {
        var ba = System.Text.Encoding.UTF8.GetBytes(a);
        var bb = System.Text.Encoding.UTF8.GetBytes(b);
        return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(ba, bb);
    }

    private static ObjectResult Problem(AuthorizationFilterContext ctx, int status, string code, string message)
    {
        var correlationId = ctx.HttpContext.Items.TryGetValue("CorrelationId", out var cid)
            ? cid?.ToString()
            : ctx.HttpContext.TraceIdentifier;

        return new ObjectResult(new ApiError
        {
            Code = code,
            Message = message,
           // CorrelationId = correlationId
        })
        { StatusCode = status };
    }
}