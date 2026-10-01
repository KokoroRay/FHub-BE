using System.Net;
using System.Text.Json;
using Identity.Domain.Exceptions;

namespace Identity.API.Middlewares;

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
