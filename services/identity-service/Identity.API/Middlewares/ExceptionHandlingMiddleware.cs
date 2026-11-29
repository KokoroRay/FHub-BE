using System.Net;
using System.Text.Json;
using Identity.Domain.Exceptions;

namespace Identity.API.Middlewares;

// Middleware bắt ngoại lệ toàn cục và chuẩn hóa phản hồi lỗi JSON trả về cho client
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    // Bọc pipeline xử lý request để bắt mọi ngoại lệ chưa được xử lý
    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    // Ánh xạ từng loại domain/system exception sang HTTP status code và payload JSON tương ứng
    private Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        int statusCode;
        object response;

        switch (exception)
        {
            // Lỗi kiểm tra dữ liệu đầu vào (400 Bad Request)
            case IdentityValidationException valEx:
                statusCode = (int)HttpStatusCode.BadRequest;
                response = new
                {
                    success = false,
                    type = "ValidationError",
                    title = "Validation Failed",
                    status = statusCode,
                    errors = valEx.Errors
                };
                _logger.LogWarning(exception, "Validation failure: {Message}", exception.Message);
                break;

            // Lỗi không tìm thấy tài nguyên (404 Not Found)
            case NotFoundException notFoundEx:
                statusCode = (int)HttpStatusCode.NotFound;
                response = new
                {
                    success = false,
                    type = "NotFound",
                    title = "Resource Not Found",
                    status = statusCode,
                    detail = notFoundEx.Message
                };
                _logger.LogWarning(exception, "Resource not found: {Message}", exception.Message);
                break;

            // Lỗi xung đột dữ liệu, ví dụ trùng email hoặc tài nguyên đã tồn tại (409 Conflict)
            case ConflictException conflictEx:
                statusCode = (int)HttpStatusCode.Conflict;
                response = new
                {
                    success = false,
                    type = "Conflict",
                    title = "Resource Conflict",
                    status = statusCode,
                    detail = conflictEx.Message
                };
                _logger.LogWarning(exception, "Resource conflict: {Message}", exception.Message);
                break;

            // Lỗi chưa xác thực hoặc thông tin đăng nhập không hợp lệ (401 Unauthorized)
            case UnauthorizedException unauthEx:
                statusCode = (int)HttpStatusCode.Unauthorized;
                response = new
                {
                    success = false,
                    type = "Unauthorized",
                    title = "Authentication Required",
                    status = statusCode,
                    detail = unauthEx.Message
                };
                _logger.LogWarning(exception, "Unauthorized access: {Message}", exception.Message);
                break;

            // Lỗi tài khoản bị khóa tạm thời, trả kèm thời điểm mở khóa (403 Forbidden)
            case AccountLockedException lockedEx:
                statusCode = (int)HttpStatusCode.Forbidden;
                response = new
                {
                    success = false,
                    type = "AccountLocked",
                    title = "Account Temporarily Locked",
                    status = statusCode,
                    detail = lockedEx.Message,
                    lockedUntil = lockedEx.LockedUntil
                };
                _logger.LogWarning(exception, "Account locked: {Message}", exception.Message);
                break;

            // Lỗi không đủ quyền truy cập tài nguyên (403 Forbidden)
            case ForbiddenException forbiddenEx:
                statusCode = (int)HttpStatusCode.Forbidden;
                response = new
                {
                    success = false,
                    type = "Forbidden",
                    title = "Forbidden Access",
                    status = statusCode,
                    detail = forbiddenEx.Message
                };
                _logger.LogWarning(exception, "Forbidden access: {Message}", exception.Message);
                break;

            // Lỗi tham số truyền vào không hợp lệ (400 Bad Request)
            case ArgumentException argEx:
                statusCode = (int)HttpStatusCode.BadRequest;
                response = new
                {
                    success = false,
                    type = "BadRequest",
                    title = "Invalid Argument",
                    status = statusCode,
                    detail = argEx.Message
                };
                _logger.LogWarning(exception, "Bad argument: {Message}", exception.Message);
                break;

            // Các lỗi không lường trước còn lại (500 Internal Server Error)
            default:
                statusCode = (int)HttpStatusCode.InternalServerError;
                response = new
                {
                    success = false,
                    type = "InternalServerError",
                    title = "An unexpected error occurred",
                    status = statusCode,
                    detail = "An internal server error occurred. Please try again later."
                };
                _logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);
                break;
        }

        context.Response.StatusCode = statusCode;
        var json = JsonSerializer.Serialize(response, JsonOptions);
        return context.Response.WriteAsync(json);
    }
}
