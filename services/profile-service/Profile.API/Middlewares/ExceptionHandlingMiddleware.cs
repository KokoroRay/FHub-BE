using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Profile.Domain.Exceptions;
using System.Text.Json;

namespace Profile.API.Middlewares;

// Middleware xử lý ngoại lệ toàn cục, chuyển đổi exception từ Domain/Application thành JSON chuẩn RFC 7807 (ProblemDetails)
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    // Bắt và phân loại các ngoại lệ phát sinh trong pipeline để trả về mã HTTP tương ứng
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ProfileNotFoundException ex)
        {
            await WriteProblemAsync(context, StatusCodes.Status404NotFound, "Not Found", ex.Message);
        }
        catch (ProfileConflictException ex)
        {
            await WriteProblemAsync(context, StatusCodes.Status409Conflict, "Resource Conflict", ex.Message);
        }
        catch (ProfileValidationException ex)
        {
            await WriteValidationProblemAsync(context, ex);
        }
        catch (ProfileForbiddenException ex)
        {
            await WriteProblemAsync(context, StatusCodes.Status403Forbidden, "Forbidden", ex.Message);
        }
        catch (ArgumentException ex)
        {
            await WriteProblemAsync(context, StatusCodes.Status400BadRequest, "Bad Request", ex.Message);
        }
        catch (Exception ex)
        {
            // Ghi log lỗi chưa xử lý và trả về thông báo chung (500) để tránh lộ chi tiết nội bộ
            _logger.LogError(ex, "Unhandled exception at {Path}", context.Request.Path);
            await WriteProblemAsync(context, StatusCodes.Status500InternalServerError,
                "Internal Server Error", "An unexpected error occurred. Please try again later.");
        }
    }

    // Ghi response lỗi dạng ProblemDetails (application/problem+json) theo mã HTTP
    private static async Task WriteProblemAsync(HttpContext context, int statusCode, string title, string detail)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        var problem = new ProblemDetails
        {
            Type = GetProblemType(statusCode),
            Title = title,
            Status = statusCode,
            Detail = detail,
            Instance = context.Request.Path
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }

    // Ghi response lỗi validation (400 Bad Request) kèm danh sách lỗi chi tiết theo từng trường
    private static async Task WriteValidationProblemAsync(HttpContext context, ProfileValidationException ex)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        context.Response.ContentType = "application/problem+json";

        var problem = new ValidationProblemDetails(
            ex.Errors.ToDictionary(k => k.Key, v => v.Value))
        {
            Type = "https://tools.ietf.org/html/rfc7807",
            Title = "Validation Failed",
            Status = StatusCodes.Status400BadRequest,
            Detail = ex.Message,
            Instance = context.Request.Path
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }

    // Ánh xạ HTTP status code sang URI chuẩn RFC 7231 tương ứng
    private static string GetProblemType(int statusCode) => statusCode switch
    {
        400 => "https://tools.ietf.org/html/rfc7231#section-6.5.1",
        403 => "https://tools.ietf.org/html/rfc7231#section-6.5.3",
        404 => "https://tools.ietf.org/html/rfc7231#section-6.5.4",
        409 => "https://tools.ietf.org/html/rfc7231#section-6.5.8",
        _   => "https://tools.ietf.org/html/rfc7231#section-6.6.1"
    };
}
