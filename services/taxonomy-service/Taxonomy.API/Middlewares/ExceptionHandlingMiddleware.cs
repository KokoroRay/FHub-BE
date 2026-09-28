using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.API.Middlewares;

/// <summary>
/// Global exception handling middleware.
/// Maps known domain and application exceptions to appropriate HTTP status codes.
/// Unknown exceptions are treated as HTTP 500 to avoid leaking internal details.
/// </summary>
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

    private Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        int statusCode;
        object response;

        switch (exception)
        {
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
