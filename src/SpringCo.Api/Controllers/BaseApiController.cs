using Microsoft.AspNetCore.Mvc;
using SpringCo.Api.Common;
using SpringCo.Application.Common;

namespace SpringCo.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
public abstract class BaseApiController : ControllerBase
{
    protected IActionResult FromResult<T>(Result<T> result)
    {
        if (result.Success) return Ok(new { success = true, data = result.Data });
        return MapError(result.Code!, result.Message!);
    }

    protected IActionResult FromResult(Result result)
    {
        if (result.Success) return Ok(new { success = true, message = result.Message });
        return MapError(result.Code!, result.Message!);
    }

    private IActionResult MapError(string code, string message)
    {
        var status = code switch
        {
            "NOT_FOUND" => 404,
            "EMAIL_TAKEN" or "PHONE_TAKEN" or "ACCOUNT_HAS_FUNDS"
                or "CUSTOMER_HAS_FUNDS" or "INSUFFICIENT_FUNDS" => 409,
            "NOT_ELIGIBLE" => 422,
            _ => 400
        };
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString();
        return StatusCode(status, new ApiError { Code = code, Message = message, CorrelationId = correlationId });
    }
}
