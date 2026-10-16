using Governance.Application.Features.Queries.SupportTickets;
using Governance.Application.Validators.SupportTickets;
using Xunit;

namespace Governance.Tests.Validators.SupportTickets;

public class GetOwnSupportTicketsListQueryValidatorTests
{
    private readonly GetOwnSupportTicketsListQueryValidator _validator = new();

    [Fact]
    public void Should_BeValid_When_DefaultValuesProvided()
    {
        var query = new GetOwnSupportTicketsListQuery
        {
            SubmitterUserId = 101,
            PageNumber = 1,
            PageSize = 20
        };

        var result = _validator.Validate(query);
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Should_HaveError_When_SubmitterUserIdIsInvalid(long userId)
    {
        var query = new GetOwnSupportTicketsListQuery { SubmitterUserId = userId };
        var result = _validator.Validate(query);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "SubmitterUserId");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Should_HaveError_When_PageNumberIsInvalid(int pageNumber)
    {
        var query = new GetOwnSupportTicketsListQuery
        {
            SubmitterUserId = 101,
            PageNumber = pageNumber
        };
        var result = _validator.Validate(query);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "PageNumber");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)] // MaxPageSize is 100
    public void Should_HaveError_When_PageSizeIsOutOfRange(int pageSize)
    {
        var query = new GetOwnSupportTicketsListQuery
        {
            SubmitterUserId = 101,
            PageSize = pageSize
        };
        var result = _validator.Validate(query);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "PageSize");
    }

    [Theory]
    [InlineData("OPEN")]
    [InlineData("RESOLVED")]
    [InlineData("closed")]
    public void Should_BeValid_When_ValidStatusProvided(string status)
    {
        var query = new GetOwnSupportTicketsListQuery
        {
            SubmitterUserId = 101,
            Status = status
        };
        var result = _validator.Validate(query);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Should_HaveError_When_InvalidStatusProvided()
    {
        var query = new GetOwnSupportTicketsListQuery
        {
            SubmitterUserId = 101,
            Status = "NON_EXISTENT_STATUS"
        };
        var result = _validator.Validate(query);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Status");
    }

    [Fact]
    public void Should_HaveError_When_SearchTermContainsHtmlTags()
    {
        var query = new GetOwnSupportTicketsListQuery
        {
            SubmitterUserId = 101,
            SearchTerm = "test <script>alert(1)</script>"
        };
        var result = _validator.Validate(query);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "SearchTerm");
    }
}

