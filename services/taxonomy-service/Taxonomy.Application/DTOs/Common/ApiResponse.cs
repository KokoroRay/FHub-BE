namespace Taxonomy.Application.DTOs.Common;

// Khuôn mẫu phản hồi API chuẩn hóa có kèm dữ liệu payload trả về từ endpoint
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

// Biến thể phản hồi API không có dữ liệu payload (ví dụ: thao tác xóa)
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
