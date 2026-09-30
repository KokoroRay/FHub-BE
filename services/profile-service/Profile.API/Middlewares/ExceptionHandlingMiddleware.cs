using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Profile.Domain.Exceptions;
using System.Text.Json;

// ╔══════════════════════════════════════════════════════════════════════════════╗
// ║  PROFILE SERVICE — EXCEPTION HANDLING MIDDLEWARE                            ║
// ║  Tầng: API Layer (Middleware Pipeline)                                      ║
// ║  Mục đích: Bắt toàn bộ các exception ném ra trong quá trình xử lý request.  ║
// ║            Đảm bảo rằng thay vì bị sập server (500) hoặc trả về HTML lỗi,   ║
// ║            API luôn trả về JSON lỗi chuẩn mực (ProblemDetails RFC 7807)     ║
// ║            giúp Frontend dễ dàng parse và hiển thị.                         ║
// ╚══════════════════════════════════════════════════════════════════════════════╝
namespace Profile.API.Middlewares;

/// <summary>
/// Global exception handler: bắt tất cả exception từ Domain/Application
/// và trả về JSON chuẩn RFC 7807 (Problem Details).
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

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
            _logger.LogError(ex, "Unhandled exception at {Path}", context.Request.Path);
            await WriteProblemAsync(context, StatusCodes.Status500InternalServerError,
                "Internal Server Error", "An unexpected error occurred. Please try again later.");
        }
    }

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

    private static string GetProblemType(int statusCode) => statusCode switch
    {
        400 => "https://tools.ietf.org/html/rfc7231#section-6.5.1",
        403 => "https://tools.ietf.org/html/rfc7231#section-6.5.3",
        404 => "https://tools.ietf.org/html/rfc7231#section-6.5.4",
        409 => "https://tools.ietf.org/html/rfc7231#section-6.5.8",
        _   => "https://tools.ietf.org/html/rfc7231#section-6.6.1"
    };
}
