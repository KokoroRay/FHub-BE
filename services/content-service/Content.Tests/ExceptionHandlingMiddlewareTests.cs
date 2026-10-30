using System.Text.Json;
using Content.API.Middlewares;
using Content.Domain.Exceptions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace Content.Tests;

public sealed class ExceptionHandlingMiddlewareTests
{
    public static IEnumerable<object[]> DomainErrors()
    {
        foreach (var kind in new[] { "article", "material", "review", "workflow", "question", "answer", "series" })
        {
            foreach (var (code, status) in new[] { ("NOT_FOUND", 404), ("FORBIDDEN", 403), ("UNAUTHORIZED", 401), ("OTHER", 400) })
                yield return new object[] { kind, code, status };
            var conflicts = kind == "article" ? new[] { "ARTICLE_LOCKED", "INVALID_TRANSITION" } : new[] { "CONFLICT", "INVALID_STATE" };
            foreach (var code in conflicts) yield return new object[] { kind, code, 409 };
        }
        yield return new object[] { "article", "VERSION_CONFLICT", 412 };
        yield return new object[] { "article", "PRECONDITION_REQUIRED", 428 };
        yield return new object[] { "material", "FILE_TOO_LARGE", 413 };
        yield return new object[] { "question", "DISCUSSION_LOCKED", 409 };
        yield return new object[] { "answer", "QUESTION_LOCKED", 409 };
    }

    [Theory]
    [MemberData(nameof(DomainErrors))]
    public async Task Domain_errors_preserve_code_and_message(string kind, string code, int status)
    {
        Exception error = kind switch
        {
            "article" => new ArticleException(code, "domain message"),
            "material" => new StudyMaterialException(code, "domain message"),
            "review" => new CourseReviewException(code, "domain message"),
            "workflow" => new WorkflowException(code, "domain message"),
            "question" => new QuestionException(code, "domain message"),
            "answer" => new AnswerException(code, "domain message"),
            _ => new SeriesException(code, "domain message")
        };
        var (context, json) = await Invoke(error);
        using (json)
        {
            Assert.Equal(status, context.Response.StatusCode);
            Assert.Equal(code, json.RootElement.GetProperty("code").GetString());
            Assert.Equal("domain message", json.RootElement.GetProperty("message").GetString());
            Assert.False(json.RootElement.GetProperty("success").GetBoolean());
            Assert.Equal("trace-test", json.RootElement.GetProperty("traceId").GetString());
        }
    }

    [Theory]
    [InlineData("validation", 400, "VALIDATION_ERROR")]
    [InlineData("concurrency", 412, "VERSION_CONFLICT")]
    [InlineData("unique", 409, "CONFLICT")]
    [InlineData("bad-request", 413, "INVALID_REQUEST")]
    [InlineData("transient", 503, "DATABASE_UNAVAILABLE")]
    [InlineData("update-transient", 503, "DATABASE_UNAVAILABLE")]
    [InlineData("update-other", 500, "INTERNAL_ERROR")]
    [InlineData("unknown", 500, "INTERNAL_ERROR")]
    public async Task Infrastructure_errors_have_safe_responses(string kind, int status, string code)
    {
        var transient = new NpgsqlException("private connection details", new TimeoutException());
        Exception error = kind switch
        {
            "validation" => new ValidationException(new[] { new ValidationFailure("Title", "Title is required") }),
            "concurrency" => new DbUpdateConcurrencyException(),
            "unique" => new DbUpdateException("private sql", new PostgresException("duplicate", "ERROR", "ERROR", PostgresErrorCodes.UniqueViolation)),
            "bad-request" => new BadHttpRequestException("private request", 413),
            "transient" => transient,
            "update-transient" => new DbUpdateException("private sql", transient),
            "update-other" => new DbUpdateException("private sql", new InvalidOperationException()),
            _ => new InvalidOperationException("private exception")
        };
        var (context, json) = await Invoke(error);
        using (json)
        {
            Assert.Equal(status, context.Response.StatusCode);
            Assert.Equal(code, json.RootElement.GetProperty("code").GetString());
            Assert.DoesNotContain("private", json.RootElement.GetRawText());
            if (kind == "validation") Assert.Equal("Title is required", json.RootElement.GetProperty("errors")[0].GetString());
        }
    }

    [Fact]
    public async Task Successful_request_continues_pipeline()
    {
        var context = new DefaultHttpContext();
        var middleware = new ExceptionHandlingMiddleware(c => { c.Response.StatusCode = 204; return Task.CompletedTask; }, NullLogger<ExceptionHandlingMiddleware>.Instance);
        await middleware.Invoke(context);
        Assert.Equal(204, context.Response.StatusCode);
    }

    [Fact]
    public async Task Aborted_request_returns_499_without_json()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var context = new DefaultHttpContext { RequestAborted = cancellation.Token };
        context.Response.Body = new MemoryStream();
        await new ExceptionHandlingMiddleware(_ => throw new OperationCanceledException(), NullLogger<ExceptionHandlingMiddleware>.Instance).Invoke(context);
        Assert.Equal(499, context.Response.StatusCode);
        Assert.Equal(0, context.Response.Body.Length);
    }

    private static async Task<(DefaultHttpContext, JsonDocument)> Invoke(Exception error)
    {
        var context = new DefaultHttpContext { TraceIdentifier = "trace-test" };
        context.Response.Body = new MemoryStream();
        await new ExceptionHandlingMiddleware(_ => throw error, NullLogger<ExceptionHandlingMiddleware>.Instance).Invoke(context);
        context.Response.Body.Position = 0;
        return (context, await JsonDocument.ParseAsync(context.Response.Body));
    }
}
