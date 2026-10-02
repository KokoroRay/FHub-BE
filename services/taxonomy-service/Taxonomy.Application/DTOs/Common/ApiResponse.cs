namespace Taxonomy.Application.DTOs.Common;

/// <summary>
/// Standardised API response envelope returned by every endpoint.
/// </summary>
/// <typeparam name="T">Payload type.</typeparam>
public sealed class ApiResponse<T>
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public T? Data { get; init; }
    public IReadOnlyList<string>? Errors { get; init; }

    private ApiResponse() { }

    public static ApiResponse<T> Ok(T data, string message = "Request completed successfully.")
        => new() { Success = true, Message = message, Data = data };

    public static ApiResponse<T> Created(T data, string message = "Resource created successfully.")
        => new() { Success = true, Message = message, Data = data };

    public static ApiResponse<T> Fail(string message, IEnumerable<string>? errors = null)
        => new() { Success = false, Message = message, Errors = errors?.ToList().AsReadOnly() };

    public static ApiResponse<T> Fail(string message, string singleError)
        => Fail(message, new[] { singleError });
}

/// <summary>
/// Non-generic variant for responses with no payload (e.g., Delete).
/// </summary>
public sealed class ApiResponse
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public IReadOnlyList<string>? Errors { get; init; }

    private ApiResponse() { }

    public static ApiResponse Ok(string message = "Request completed successfully.")
        => new() { Success = true, Message = message };

    public static ApiResponse Fail(string message, IEnumerable<string>? errors = null)
        => new() { Success = false, Message = message, Errors = errors?.ToList().AsReadOnly() };

    public static ApiResponse Fail(string message, string singleError)
        => Fail(message, new[] { singleError });
}
