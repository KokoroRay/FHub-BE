using Governance.Application.Features.Commands.SupportTickets;
using Governance.Application.Validators.SupportTickets;
using Xunit;

namespace Governance.Tests.Validators.SupportTickets;

public class AddSupportTicketReplyCommandValidatorTests
{
    private readonly AddSupportTicketReplyCommandValidator _validator = new();

    [Theory]
    [InlineData(0, 1, "Body")]
    [InlineData(1, 0, "Body")]
    [InlineData(1, 1, "")]
    [InlineData(1, 1, null)]
    public void Should_HaveError_When_InvalidData(long ticketId, long senderId, string body)
    {
        var command = new AddSupportTicketReplyCommand
        {
            SupportTicketId = ticketId,
            SenderAccountId = senderId,
            Body = body
        };

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Should_HaveError_When_BodyExceedsMaxLength()
    {
        var command = new AddSupportTicketReplyCommand
        {
            SupportTicketId = 1,
            SenderAccountId = 1,
            Body = new string('A', 4001)
        };

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Body");
    }

    [Fact]
    public void Should_BeValid_When_RequestIsValid()
    {
        var command = new AddSupportTicketReplyCommand
        {
            SupportTicketId = 1,
            SenderAccountId = 1,
            Body = "Valid reply body",
            AttachmentUrl = "http://example.com/image.png"
        };

        var result = _validator.Validate(command);
        Assert.True(result.IsValid);
    }
}
