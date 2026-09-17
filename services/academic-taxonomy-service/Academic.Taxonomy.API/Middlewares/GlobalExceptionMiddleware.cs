using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Academic.Taxonomy.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Academic.Taxonomy.API.Middlewares;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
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
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred during HTTP request execution: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        HttpStatusCode statusCode;
        object responsePayload;

        switch (exception)
        {
            case ValidationException valEx:
                statusCode = HttpStatusCode.BadRequest;
                var errors = valEx.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.ErrorMessage).ToArray()
                    );

                responsePayload = new
                {
                    status = (int)statusCode,
                    title = "Validation Failed",
                    errors = errors
                };
                break;

            case CampusNotFoundException notFoundEx:
                statusCode = HttpStatusCode.NotFound;
                responsePayload = new
                {
                    status = (int)statusCode,
                    title = "Not Found",
                    detail = notFoundEx.Message
                };
                break;

            case CampusAlreadyExistsException conflictEx:
                statusCode = HttpStatusCode.Conflict;
                responsePayload = new
                {
                    status = (int)statusCode,
                    title = "Conflict",
                    detail = conflictEx.Message,
                    // Trả về field và value bị trùng để client hiển thị lỗi chính xác cho người dùng
                    field = conflictEx.FieldName,
                    value = conflictEx.Value
                };
                break;

            case CampusInUseException inUseEx:
                statusCode = HttpStatusCode.Conflict;
                responsePayload = new
                {
                    status = (int)statusCode,
                    title = "Conflict",
                    detail = inUseEx.Message
                };
                break;

            case AcademicTaxonomyException domainEx:
                statusCode = HttpStatusCode.BadRequest;
                responsePayload = new
                {
                    status = (int)statusCode,
                    title = "Bad Request",
                    detail = domainEx.Message
                };
                break;

            default:
                statusCode = HttpStatusCode.InternalServerError;
                responsePayload = new
                {
                    status = (int)statusCode,
                    title = "Internal Server Error",
                    detail = "An unexpected error occurred on the server. Please try again later."
                };
                break;
        }

        context.Response.StatusCode = (int)statusCode;
        var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        return context.Response.WriteAsync(JsonSerializer.Serialize(responsePayload, jsonOptions));
    }
}
