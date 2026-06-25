using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SpringCo.Api.Common;
using SpringCo.Domain.Exceptions;

namespace SpringCo.Api.Middleware;

/// <summary>
/// Translates exceptions into the standardized error envelope and maps each
/// category to the correct HTTP status code.
/// </summary>
public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString();
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var (status, code, message, errors) = Map(ex);

            // Sensitive data is never logged; the exception type + correlation id is enough.
            _logger.LogError(ex, "Unhandled {Code} on {Path} [{CorrelationId}]",
                code, context.Request.Path, correlationId);

            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json";
            var payload = new ApiError
            {
                Code = code, Message = message, CorrelationId = correlationId, Errors = errors
            };
            await context.Response.WriteAsync(JsonSerializer.Serialize(payload,
                new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
        }
    }

    private static (int, string, string, IDictionary<string, string[]>?) Map(Exception ex) => ex switch
    {
        ValidationException v => (422, "VALIDATION_ERROR", "One or more validation errors occurred.",
            v.Errors.GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),
        InsufficientFundsException d => (409, d.Code, d.Message, null),
        AccountLimitExceededException d => (409, d.Code, d.Message, null),
        SameAccountTransferException d => (400, d.Code, d.Message, null),
        CrossOwnerTransferException d => (403, d.Code, d.Message, null),
        InvalidAmountException d => (400, d.Code, d.Message, null),
        InactiveAccountException d => (409, d.Code, d.Message, null),
        EntityNotFoundException d => (404, d.Code, d.Message, null),
        DomainException d => (400, d.Code, d.Message, null),
        DbUpdateConcurrencyException => (409, "CONCURRENCY_CONFLICT",
            "The record was modified by another operation. Please retry.", null),
        UnauthorizedAccessException => (401, "UNAUTHORIZED", "Authentication required.", null),
        _ => (500, "INTERNAL_ERROR", "An unexpected error occurred.", null)
    };
}
