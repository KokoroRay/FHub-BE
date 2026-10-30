using System.Text.Json;
using FluentValidation;
using Governance.API.Middlewares;
using Governance.Application.Behaviors;
using Governance.Application.Features.Commands.Verifications;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using Governance.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Governance.Tests;

public sealed class ApplicationBoundaryTests
{
    private sealed record Request(string Name);
    private sealed class NameValidator : AbstractValidator<Request>
    {
        public NameValidator() => RuleFor(x => x.Name).NotEmpty().WithMessage("Name required");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Valid_pipeline_invokes_next_and_preserves_response(bool withValidator)
    {
        var pipeline = new ValidationBehavior<Request, int>(withValidator ? new[] { new NameValidator() } : Array.Empty<IValidator<Request>>());
        var calls = 0;
        var response = await pipeline.Handle(new("valid"), _ => { calls++; return Task.FromResult(42); }, default);
        Assert.Equal(42, response); Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Invalid_pipeline_groups_errors_and_does_not_call_handler()
    {
        var pipeline = new ValidationBehavior<Request, int>(new[] { new NameValidator(), new NameValidator() });
        var error = await Assert.ThrowsAsync<GovernanceValidationException>(() => pipeline.Handle(new(""), _ => throw new InvalidOperationException("Handler must not run"), default));
        Assert.Equal(new[] { "Name required", "Name required" }, error.Errors["Name"]);
    }

    [Theory]
    [InlineData("STUDENT_ID", " SE123456 ")]
    [InlineData("organization", null)]
    [InlineData("PROFESSIONAL", null)]
    public async Task Submit_verification_normalizes_and_persists_request(string type, string? studentCode)
    {
        var requests = new Mock<IVerificationRequestRepository>();
        ManualVerificationRequest? saved = null;
        requests.Setup(x => x.AddAsync(It.IsAny<ManualVerificationRequest>(), It.IsAny<CancellationToken>())).Callback<ManualVerificationRequest, CancellationToken>((r, _) => { r.ManualVerificationRequestId = 9; saved = r; }).Returns(Task.CompletedTask);
        var handler = new SubmitVerificationRequestHandler(requests.Object, Mock.Of<IGovernanceAccountRepository>(), MapperHelper.Create());
        var result = await handler.Handle(new(10, type, studentCode, " https://example.com/evidence ", " reason "), default);
        Assert.NotNull(saved);
        Assert.Equal(type.ToUpperInvariant(), saved.VerificationType);
        Assert.Equal(studentCode?.Trim(), saved.StudentCode);
        Assert.Equal("https://example.com/evidence", saved.EvidenceUrl);
        Assert.Equal("reason", saved.RequestReason);
        Assert.Equal("PENDING", saved.Status);
        Assert.NotNull(result);
        requests.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("UNKNOWN", "SE123456")]
    [InlineData("STUDENT_ID", null)]
    [InlineData("student_id", " ")]
    public async Task Invalid_verification_is_rejected_before_write(string type, string? studentCode)
    {
        var requests = new Mock<IVerificationRequestRepository>();
        var handler = new SubmitVerificationRequestHandler(requests.Object, Mock.Of<IGovernanceAccountRepository>(), MapperHelper.Create());
        await Assert.ThrowsAsync<ArgumentException>(() => handler.Handle(new(10, type, studentCode, null, null), default));
        requests.Verify(x => x.AddAsync(It.IsAny<ManualVerificationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Pending_verification_prevents_duplicate_submission()
    {
        var requests = new Mock<IVerificationRequestRepository>();
        requests.Setup(x => x.GetPendingByAccountIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(new ManualVerificationRequest());
        var handler = new SubmitVerificationRequestHandler(requests.Object, Mock.Of<IGovernanceAccountRepository>(), MapperHelper.Create());
        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(new(10, "PROFESSIONAL", null, null, null), default));
        requests.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("validation", 400, "ValidationError")]
    [InlineData("missing", 404, "NotFound")]
    [InlineData("conflict", 409, "Conflict")]
    [InlineData("argument", 400, "BadRequest")]
    [InlineData("unknown", 500, "InternalServerError")]
    public async Task Middleware_maps_errors_and_hides_internal_details(string kind, int status, string type)
    {
        Exception error = kind switch
        {
            "validation" => new GovernanceValidationException(new Dictionary<string, string[]> { ["Name"] = new[] { "required" } }),
            "missing" => new NotFoundException("Report", 10),
            "conflict" => new ConflictException("conflict"),
            "argument" => new ArgumentException("invalid argument"),
            _ => new InvalidOperationException("secret connection details")
        };
        var context = new DefaultHttpContext(); context.Response.Body = new MemoryStream();
        await new ExceptionHandlingMiddleware(_ => throw error, NullLogger<ExceptionHandlingMiddleware>.Instance).Invoke(context);
        Assert.Equal(status, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        using var json = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal(type, json.RootElement.GetProperty("type").GetString());
        if (status == 500) Assert.DoesNotContain("secret", json.RootElement.GetRawText());
        if (kind == "validation") Assert.Equal("required", json.RootElement.GetProperty("errors").GetProperty("Name")[0].GetString());
    }
}
