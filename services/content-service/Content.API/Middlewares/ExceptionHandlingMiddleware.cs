using Content.Application.DTOs.Articles;
using Content.Domain.Exceptions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Content.API.Middlewares;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        try { await next(context); }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            if (!context.Response.HasStarted) context.Response.StatusCode = 499;
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            var (status, code, message) = ex switch
            {
                ValidationException => (400, "VALIDATION_ERROR", "Invalid request."),
                ArticleException a => (a.Code switch
                {
                    "NOT_FOUND" => 404, "FORBIDDEN" => 403, "UNAUTHORIZED" => 401,
                    "VERSION_CONFLICT" => 412, "PRECONDITION_REQUIRED" => 428,
                    "ARTICLE_LOCKED" or "INVALID_TRANSITION" => 409,
                    _ => 400
                }, a.Code, a.Message),
                StudyMaterialException s => (s.Code switch
                {
                    "NOT_FOUND" => 404, "FORBIDDEN" => 403, "UNAUTHORIZED" => 401,
                    "CONFLICT" or "INVALID_STATE" => 409,
                    "FILE_TOO_LARGE" => 413,
                    _ => 400
                }, s.Code, s.Message),
                CourseReviewException cr => (cr.Code switch
                {
                    "NOT_FOUND" => 404, "FORBIDDEN" => 403, "UNAUTHORIZED" => 401,
                    "CONFLICT" or "INVALID_STATE" => 409,
                    _ => 400
                }, cr.Code, cr.Message),
                WorkflowException w => (w.Code switch
                {
                    "NOT_FOUND" => 404, "FORBIDDEN" => 403, "UNAUTHORIZED" => 401,
                    "CONFLICT" or "INVALID_STATE" => 409,
                    _ => 400
                }, w.Code, w.Message),
                QuestionException q => (q.Code switch
                {
                    "NOT_FOUND" => 404, "FORBIDDEN" => 403, "UNAUTHORIZED" => 401,
                    "CONFLICT" or "INVALID_STATE" or "DISCUSSION_LOCKED" => 409,
                    _ => 400
                }, q.Code, q.Message),
                AnswerException ans => (ans.Code switch
                {
                    "NOT_FOUND" => 404, "FORBIDDEN" => 403, "UNAUTHORIZED" => 401,
                    "CONFLICT" or "INVALID_STATE" or "QUESTION_LOCKED" => 409,
                    _ => 400
                }, ans.Code, ans.Message),
                SeriesException ser => (ser.Code switch
                {
                    "NOT_FOUND" => 404, "FORBIDDEN" => 403, "UNAUTHORIZED" => 401,
                    "CONFLICT" or "INVALID_STATE" => 409,
                    _ => 400
                }, ser.Code, ser.Message),
                DbUpdateConcurrencyException => (412, "VERSION_CONFLICT", "The article changed. Reload it before retrying."),
                DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } => (409, "CONFLICT", "A record with these details already exists."),
                BadHttpRequestException bad => (bad.StatusCode, "INVALID_REQUEST", "Invalid request."),
                NpgsqlException { IsTransient: true } => (503, "DATABASE_UNAVAILABLE", "Database temporarily unavailable."),
                DbUpdateException { InnerException: NpgsqlException { IsTransient: true } } => (503, "DATABASE_UNAVAILABLE", "Database temporarily unavailable."),
                _ => (500, "INTERNAL_ERROR", "An unexpected error occurred.")
            };
            if (status >= 500) logger.LogError(ex, "Request failed: {Code}, TraceId={TraceId}", code, context.TraceIdentifier);
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new ApiResponse<object>(false, message, null,
                ex is ValidationException validation ? validation.Errors.Select(e => e.ErrorMessage).ToArray() : null,
                code, context.TraceIdentifier), context.RequestAborted);
        }
    }
}
