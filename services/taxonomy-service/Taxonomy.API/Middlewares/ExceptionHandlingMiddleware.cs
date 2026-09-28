using FluentValidation;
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

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, message, errors) = exception switch
        {
            // 400 — Validation failures from FluentValidation pipeline
            ValidationException ve => (
                HttpStatusCode.BadRequest,
                "One or more validation errors occurred.",
                (IEnumerable<string>)ve.Errors.Select(e => e.ErrorMessage)),

            // 404 — Entity not found
            CourseNodeNotFoundException nfe => (
                HttpStatusCode.NotFound,
                nfe.Message,
                (IEnumerable<string>)new[] { nfe.Message }),

            // 409 — Uniqueness conflict
            CourseCodeAlreadyExistsException ce => (
                HttpStatusCode.Conflict,
                ce.Message,
                (IEnumerable<string>)new[] { ce.Message }),

            // 409 — Already in target state
            CourseNodeAlreadyInactiveException ai => (
                HttpStatusCode.Conflict,
                ai.Message,
                (IEnumerable<string>)new[] { ai.Message }),

            // 400 — Bad argument
            ArgumentException ae => (
                HttpStatusCode.BadRequest,
                ae.Message,
                (IEnumerable<string>)new[] { ae.Message }),

            // 401 — Unauthorised
            UnauthorizedAccessException => (
                HttpStatusCode.Unauthorized,
                "Authentication is required.",
                (IEnumerable<string>)new[] { "Unauthorized." }),

            // 500 — Catch-all; never expose internal details
            _ => (
                HttpStatusCode.InternalServerError,
                "An unexpected error occurred. Please try again later.",
                (IEnumerable<string>)Array.Empty<string>())
        };

        // Log at appropriate severity
        if (statusCode == HttpStatusCode.InternalServerError)
            _logger.LogError(exception, "Unhandled exception for {Method} {Path}",
                context.Request.Method, context.Request.Path);
        else
            _logger.LogWarning(exception, "Handled exception ({StatusCode}) for {Method} {Path}",
                (int)statusCode, context.Request.Method, context.Request.Path);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var body = new
        {
            success = false,
            message,
            data = (object?)null,
            errors = errors.ToArray()
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions));
    }
}
