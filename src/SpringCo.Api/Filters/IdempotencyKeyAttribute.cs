using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SpringCo.Api.Common;

namespace SpringCo.Api.Filters;

/// <summary>
/// Requires a non-empty Idempotency-Key header on mutating money endpoints and
/// exposes it to the action via HttpContext.Items["IdempotencyKey"].
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RequireIdempotencyKeyAttribute : Attribute, IActionFilter
{
    private const string Header = "Idempotency-Key";

    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.HttpContext.Request.Headers.TryGetValue(Header, out var key)
            || string.IsNullOrWhiteSpace(key))
        {
            context.Result = new BadRequestObjectResult(new ApiError
            {
                Code = "IDEMPOTENCY_KEY_REQUIRED",
                Message = $"The {Header} header is required for this operation."
            });
            return;
        }
        context.HttpContext.Items["IdempotencyKey"] = key.ToString();
    }

    public void OnActionExecuted(ActionExecutedContext context) { }
}
