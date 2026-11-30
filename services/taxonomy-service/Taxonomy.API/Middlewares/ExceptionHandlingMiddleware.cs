using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using System.Net;
using System.Text.Json;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.API.Middlewares;

// Middleware xử lý ngoại lệ toàn cục: ánh xạ lỗi nghiệp vụ sang mã HTTP phù hợp và ẩn chi tiết lỗi 500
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

    // Chuyển tiếp request và bắt mọi ngoại lệ chưa được xử lý trong pipeline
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

    // Phân loại ngoại lệ, ghi log và trả về response JSON chuẩn hóa theo mã trạng thái HTTP
    private Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        int statusCode;
        object response;

        switch (exception)
        {
            // Lỗi kiểm tra dữ liệu đầu vào -> 400 Bad Request
            case ValidationException valEx:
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

            // Không tìm thấy tài nguyên -> 404 Not Found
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

            // Xung đột dữ liệu (trùng mã, trạng thái không hợp lệ) -> 409 Conflict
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

            // Vi phạm ràng buộc khóa ngoại ở DB (ví dụ xóa bản ghi còn dữ liệu phụ thuộc) -> 409 Conflict
            case DbUpdateException dbEx when dbEx.InnerException is PostgresException pgEx &&
                                             pgEx.SqlState == PostgresErrorCodes.ForeignKeyViolation:
                statusCode = (int)HttpStatusCode.Conflict;
                response = new
                {
                    type = "Conflict",
                    title = "Resource Conflict",
                    status = statusCode,
                    detail = "Cannot perform this operation because the record is referenced by dependent data."
                };
                _logger.LogWarning(dbEx, "Foreign key constraint violation: {ConstraintName}", pgEx.ConstraintName);
                break;

            // Lỗi không xác định -> 500 Internal Server Error (không lộ thông tin nội bộ)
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
        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        return context.Response.WriteAsync(json);
    }
}
