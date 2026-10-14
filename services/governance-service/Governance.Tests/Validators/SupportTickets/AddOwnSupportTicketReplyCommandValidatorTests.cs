using Governance.Application.Features.Commands.SupportTickets;
using Governance.Application.Validators.SupportTickets;
using Xunit;

namespace Governance.Tests.Validators.SupportTickets;

public class AddOwnSupportTicketReplyCommandValidatorTests
{
    private readonly AddOwnSupportTicketReplyCommandValidator _validator = new();

    private static AddOwnSupportTicketReplyCommand CreateValidCommand() => new()
    {
        SupportTicketId = 1,
        SubmitterUserId = 101,
        Body = "Dạ em đã thử lại nhưng vẫn gặp lỗi tương tự.",
        AttachmentUrl = "https://example.com/screenshot.png"
    };

    [Fact]
    public void Should_BeValid_When_AllFieldsAreValid()
    {
        var command = CreateValidCommand();
        var result = _validator.Validate(command);
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0, 101)]
    [InlineData(1, 0)]
    public void Should_HaveError_When_IdsAreInvalid(long ticketId, long userId)
    {
        var command = CreateValidCommand();
        command.SupportTicketId = ticketId;
        command.SubmitterUserId = userId;

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A")] // Min length is 2
    public void Should_HaveError_When_BodyIsInvalid(string? body)
    {
        var command = CreateValidCommand();
        command.Body = body!;

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Body");
    }

    [Fact]
    public void Should_HaveError_When_BodyExceedsMaxLength()
    {
        var command = CreateValidCommand();
        command.Body = new string('A', 4001);

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Body");
    }

    [Theory]
    [InlineData("Nội dung <script>alert('xss')</script>")]
    [InlineData("Nội dung <img src=x onerror=hack()>")]
    [InlineData("Nội dung có DROP TABLE SupportTickets")]
    public void Should_HaveError_When_BodyContainsHtmlOrSqlPayload(string body)
    {
        var command = CreateValidCommand();
        command.Body = body;

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Body");
    }

    [Theory]
    [InlineData("ftp://invalid-scheme.com/file.png")]
    [InlineData("javascript:alert(1)")]
    [InlineData("not-a-valid-url")]
    [InlineData("https://")]
    public void Should_HaveError_When_AttachmentUrlIsInvalid(string invalidUrl)
    {
        var command = CreateValidCommand();
        command.AttachmentUrl = invalidUrl;

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "AttachmentUrl");
    }
}

