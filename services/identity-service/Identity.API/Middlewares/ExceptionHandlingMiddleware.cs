using System;
using System.Collections.Generic;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Identity.Domain.Exceptions;

namespace Identity.API.Middlewares;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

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
        context.Response.ContentType = "application/json";

        int statusCode;
        string title;
        string detail = exception.Message;
        IDictionary<string, string[]>? errors = null;

        switch (exception)
        {
            case AppValidationException valEx:
                statusCode = (int)HttpStatusCode.BadRequest;
                title = "Validation Failed";
                errors = valEx.Errors;
                _logger.LogWarning(valEx, "Validation failed: {Message}", valEx.Message);
                break;

            case NotFoundException nfEx:
                statusCode = (int)HttpStatusCode.NotFound;
                title = "Resource Not Found";
                _logger.LogWarning(nfEx, "Resource not found: {Message}", nfEx.Message);
                break;

            case ConflictException confEx:
                statusCode = (int)HttpStatusCode.Conflict;
                title = "Resource Conflict";
                _logger.LogWarning(confEx, "Conflict occurred: {Message}", confEx.Message);
                break;

            case BadRequestException badEx:
                statusCode = (int)HttpStatusCode.BadRequest;
                title = "Bad Request";
                _logger.LogWarning(badEx, "Bad request: {Message}", badEx.Message);
                break;

            case InvalidCredentialException credEx:
                statusCode = (int)HttpStatusCode.Unauthorized;
                title = "Unauthorized";
                _logger.LogWarning(credEx, "Invalid credentials.");
                break;

            case ForbiddenException forbEx:
                statusCode = (int)HttpStatusCode.Forbidden;
                title = "Forbidden";
                _logger.LogWarning(forbEx, "Access forbidden: {Message}", forbEx.Message);
                break;

            default:
                statusCode = (int)HttpStatusCode.InternalServerError;
                title = "Internal Server Error";
                detail = "An unexpected error occurred. Please try again later.";
                _logger.LogError(exception, "Unhandled exception occurred: {Message}", exception.Message);
                break;
        }

        context.Response.StatusCode = statusCode;

        var response = new
        {
            type = $"https://httpstatuses.com/{statusCode}",
            title,
            status = statusCode,
            detail,
            instance = context.Request.Path.Value,
            errors
        };

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(response, options));
    }
}

