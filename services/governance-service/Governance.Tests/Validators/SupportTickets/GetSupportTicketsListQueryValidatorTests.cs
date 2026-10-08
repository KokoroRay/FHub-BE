using Governance.Application.Features.Queries.SupportTickets;
using Governance.Application.Validators.SupportTickets;
using Xunit;

namespace Governance.Tests.Validators.SupportTickets;

public class GetSupportTicketsListQueryValidatorTests
{
    private readonly GetSupportTicketsListQueryValidator _validator = new();

    [Fact]
    public void Should_HaveError_When_PageNumberIsLessThanOne()
    {
        var query = new GetSupportTicketsListQuery { PageNumber = 0, PageSize = 10 };
        var result = _validator.Validate(query);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "PageNumber");
    }

    [Fact]
    public void Should_HaveError_When_PageSizeIsOutOfRange()
    {
        var queryZero = new GetSupportTicketsListQuery { PageNumber = 1, PageSize = 0 };
        var queryTooLarge = new GetSupportTicketsListQuery { PageNumber = 1, PageSize = 101 };
        
        Assert.False(_validator.Validate(queryZero).IsValid);
        Assert.False(_validator.Validate(queryTooLarge).IsValid);
    }

    [Fact]
    public void Should_BeValid_When_RequestIsValid()
    {
        var query = new GetSupportTicketsListQuery { PageNumber = 1, PageSize = 10 };
        var result = _validator.Validate(query);
        Assert.True(result.IsValid);
    }
}
