using Governance.Application.Features.Queries.SupportTickets;
using Governance.Application.Validators.SupportTickets;
using Xunit;

namespace Governance.Tests.Validators.SupportTickets;

public class GetOwnSupportTicketDetailQueryValidatorTests
{
    private readonly GetOwnSupportTicketDetailQueryValidator _validator = new();

    [Fact]
    public void Should_BeValid_When_IdsArePositive()
    {
        var query = new GetOwnSupportTicketDetailQuery
        {
            SupportTicketId = 1,
            SubmitterUserId = 101
        };

        var result = _validator.Validate(query);
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0, 101)]
    [InlineData(-1, 101)]
    [InlineData(1, 0)]
    [InlineData(1, -5)]
    public void Should_HaveError_When_IdsAreInvalid(long ticketId, long userId)
    {
        var query = new GetOwnSupportTicketDetailQuery
        {
            SupportTicketId = ticketId,
            SubmitterUserId = userId
        };

        var result = _validator.Validate(query);
        Assert.False(result.IsValid);
    }
}

