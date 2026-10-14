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
    [InlineData("   ")]
    [InlineData("INVALID_STATUS")]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("OPEN@#$")]
    [InlineData("STATUS_TOO_LONG_EXCEEDING_THIRTY_CHARACTERS_FAIL")]
    public void Should_HaveError_When_StatusIsInvalid(string status)
    {
        var command = new UpdateSupportTicketStatusCommand { SupportTicketId = 1, Status = status };
        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Status");
    }

    [Fact]
    public void Should_HaveError_When_StatusIsNull()
    {
        var command = new UpdateSupportTicketStatusCommand { SupportTicketId = 1, Status = null! };
        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Status");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Should_HaveError_When_HandlerAccountIdIsInvalid(long invalidHandlerId)
    {
        var command = new UpdateSupportTicketStatusCommand { SupportTicketId = 1, Status = "OPEN", HandlerAccountId = invalidHandlerId };
        var result = _validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "HandlerAccountId");
    }

    [Theory]
    [InlineData("OPEN")]
    [InlineData("open")]
    [InlineData("IN_PROGRESS")]
    [InlineData("RESOLVED")]
    [InlineData("CLOSED")]
    [InlineData("ON_HOLD")]
    [InlineData("WAITING")]
    public void Should_BeValid_When_StatusIsValid(string status)
    {
        var command = new UpdateSupportTicketStatusCommand { SupportTicketId = 1, Status = status, HandlerAccountId = 1 };
        var result = _validator.Validate(command);
        Assert.True(result.IsValid);
    }
}
