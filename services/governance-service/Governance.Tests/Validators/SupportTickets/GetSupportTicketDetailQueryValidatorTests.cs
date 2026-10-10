using Governance.Application.Features.Queries.SupportTickets;
using Governance.Application.Validators.SupportTickets;
using Xunit;

namespace Governance.Tests.Validators.SupportTickets;

public class GetSupportTicketDetailQueryValidatorTests
{
    private readonly GetSupportTicketDetailQueryValidator _validator = new();

    [Fact]
    public void Should_HaveError_When_SupportTicketIdIsInvalid()
    {
        var query = new GetSupportTicketDetailQuery { SupportTicketId = 0 };
        var result = _validator.Validate(query);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "SupportTicketId");
    }

    [Fact]
    public void Should_BeValid_When_RequestIsValid()
    {
        var query = new GetSupportTicketDetailQuery { SupportTicketId = 1 };
        var result = _validator.Validate(query);
        Assert.True(result.IsValid);
    }
}
