namespace SpringCo.Application.Common;

/// <summary>
/// Standardized operation result returned by application services and surfaced
/// to the API layer. Mirrors the success/error envelope contract.
/// </summary>
public class Result
{
    public bool Success { get; init; }
    public string? Code { get; init; }
    public string? Message { get; init; }

    public static Result Ok(string? message = null) => new() { Success = true, Message = message };
    public static Result Fail(string code, string message) =>
        new() { Success = false, Code = code, Message = message };
}

public sealed class Result<T> : Result
{
    public T? Data { get; init; }

    public static Result<T> Ok(T data, string? message = null) =>
        new() { Success = true, Data = data, Message = message };
    public static new Result<T> Fail(string code, string message) =>
        new() { Success = false, Code = code, Message = message };
}
