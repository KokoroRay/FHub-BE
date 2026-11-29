using Governance.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;

namespace Governance.API.Middlewares;

// Middleware xử lý ngoại lệ toàn cục, ánh xạ exception nghiệp vụ sang HTTP response phù hợp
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

    // Chặn và xử lý mọi ngoại lệ phát sinh trong pipeline HTTP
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

    // Chuyển đổi từng loại exception thành mã trạng thái HTTP và payload JSON chuẩn hóa
    private Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        int statusCode;
        object response;

        switch (exception)
        {
            // Lỗi kiểm tra dữ liệu đầu vào -> HTTP 400
            case GovernanceValidationException valEx:
                statusCode = (int)HttpStatusCode.BadRequest;
                response = new
                {
                    type = "ValidationError",
                    title = "Validation Failed",
                    status = statusCode,
                    errors = valEx.Errors
                };
                _logger.LogWarning(exception, "Validation failure: {Message}", exception.Message);
                break;

            // Lỗi không tìm thấy tài nguyên -> HTTP 404
            case NotFoundException notFoundEx:
                statusCode = (int)HttpStatusCode.NotFound;
                response = new
                {
                    type = "NotFound",
                    title = "Resource Not Found",
                    status = statusCode,
                    detail = notFoundEx.Message
                };
                _logger.LogWarning(exception, "Resource not found: {Message}", exception.Message);
                break;

            // Lỗi xung đột dữ liệu -> HTTP 409
            case ConflictException conflictEx:
                statusCode = (int)HttpStatusCode.Conflict;
                response = new
                {
                    type = "Conflict",
                    title = "Resource Conflict",
                    status = statusCode,
                    detail = conflictEx.Message
                };
                _logger.LogWarning(exception, "Resource conflict: {Message}", exception.Message);
                break;

            // Lỗi tham số không hợp lệ -> HTTP 400
            case ArgumentException argEx:
                statusCode = (int)HttpStatusCode.BadRequest;
                response = new
                {
                    type = "BadRequest",
                    title = "Invalid Argument",
                    status = statusCode,
                    detail = argEx.Message
                };
                _logger.LogWarning(exception, "Bad argument: {Message}", exception.Message);
                break;

            // Các lỗi không xác định -> HTTP 500, ẩn chi tiết nội bộ
            default:
                statusCode = (int)HttpStatusCode.InternalServerError;
                response = new
                {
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
