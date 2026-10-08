using Governance.Application.Features.Commands.SupportTickets;
using Governance.Application.Validators.SupportTickets;
using Xunit;

namespace Governance.Tests.Validators.SupportTickets;

public class UpdateSupportTicketStatusCommandValidatorTests
{
    private readonly UpdateSupportTicketStatusCommandValidator _validator = new();

    [Fact]
    public void Should_HaveError_When_SupportTicketIdIsInvalid()
    {
        var command = new UpdateSupportTicketStatusCommand { SupportTicketId = 0, Status = "OPEN" };
        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("INVALID_STATUS")]
    public void Should_HaveError_When_StatusIsInvalid(string status)
    {
        var command = new UpdateSupportTicketStatusCommand { SupportTicketId = 1, Status = status };
        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("OPEN")]
    [InlineData("IN_PROGRESS")]
    [InlineData("RESOLVED")]
    [InlineData("CLOSED")]
    [InlineData("ON_HOLD")]
    public void Should_BeValid_When_StatusIsValid(string status)
    {
        var command = new UpdateSupportTicketStatusCommand { SupportTicketId = 1, Status = status, HandlerAccountId = 1 };
        var result = _validator.Validate(command);
        Assert.True(result.IsValid);
    }
}
