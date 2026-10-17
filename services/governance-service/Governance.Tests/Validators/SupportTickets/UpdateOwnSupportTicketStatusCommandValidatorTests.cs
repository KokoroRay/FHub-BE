using Governance.Application.Features.Commands.SupportTickets;
using Governance.Application.Validators.SupportTickets;
using Xunit;

namespace Governance.Tests.Validators.SupportTickets;

public class UpdateOwnSupportTicketStatusCommandValidatorTests
{
    private readonly UpdateOwnSupportTicketStatusCommandValidator _validator = new();

    [Theory]
    [InlineData("CLOSED")]
    [InlineData("OPEN")]
    [InlineData("closed")]
    [InlineData("open")]
    public void Should_BeValid_When_StatusIsAllowedForStudent(string status)
    {
        var command = new UpdateOwnSupportTicketStatusCommand
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = status
        };

        var result = _validator.Validate(command);
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("IN_PROGRESS")]
    [InlineData("WAITING")]
    [InlineData("ON_HOLD")]
    [InlineData("RESOLVED")]
    [InlineData("UNKNOWN")]
    public void Should_HaveError_When_StatusIsNotAllowedForStudent(string? status)
    {
        var command = new UpdateOwnSupportTicketStatusCommand
        {
            SupportTicketId = 1,
            SubmitterUserId = 101,
            Status = status!
        };

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Status");
    }

    [Theory]
    [InlineData(0, 101)]
    [InlineData(1, 0)]
    public void Should_HaveError_When_IdsAreInvalid(long ticketId, long userId)
    {
        var command = new UpdateOwnSupportTicketStatusCommand
        {
            SupportTicketId = ticketId,
            SubmitterUserId = userId,
            Status = "CLOSED"
        };

        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
    }
}

