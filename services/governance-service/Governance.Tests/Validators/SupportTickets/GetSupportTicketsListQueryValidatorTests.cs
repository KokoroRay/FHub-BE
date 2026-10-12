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

    [Theory]
    [InlineData("INVALID_STATUS")]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("STATUS_TOO_LONG_EXCEEDING_THIRTY_CHARS_HERE")]
    public void Should_HaveError_When_StatusIsInvalid(string invalidStatus)
    {
        var query = new GetSupportTicketsListQuery { Status = invalidStatus };
        var result = _validator.Validate(query);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Status");
    }

    [Theory]
    [InlineData("OPEN")]
    [InlineData("open")]
    [InlineData("IN_PROGRESS")]
    [InlineData("RESOLVED")]
    [InlineData("CLOSED")]
    [InlineData("ON_HOLD")]
    [InlineData("WAITING")]
    public void Should_BeValid_When_StatusIsValid(string validStatus)
    {
        var query = new GetSupportTicketsListQuery { Status = validStatus };
        var result = _validator.Validate(query);
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("UNKNOWN_PRIORITY")]
    [InlineData("<tag>")]
    public void Should_HaveError_When_PriorityIsInvalid(string invalidPriority)
    {
        var query = new GetSupportTicketsListQuery { Priority = invalidPriority };
        var result = _validator.Validate(query);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Priority");
    }

    [Theory]
    [InlineData("LOW")]
    [InlineData("NORMAL")]
    [InlineData("MEDIUM")]
    [InlineData("HIGH")]
    [InlineData("URGENT")]
    public void Should_BeValid_When_PriorityIsValid(string validPriority)
    {
        var query = new GetSupportTicketsListQuery { Priority = validPriority };
        var result = _validator.Validate(query);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Should_HaveError_When_CategoryContainsHtmlOrSpecialCharacters()
    {
        var queryHtml = new GetSupportTicketsListQuery { Category = "<b>ACADEMIC</b>" };
        var querySpecial = new GetSupportTicketsListQuery { Category = "ACADEMIC@#$" };

        Assert.False(_validator.Validate(queryHtml).IsValid);
        Assert.False(_validator.Validate(querySpecial).IsValid);
    }

    [Fact]
    public void Should_HaveError_When_SearchTermExceedsLimitOrContainsHtml()
    {
        var queryTooLong = new GetSupportTicketsListQuery { SearchTerm = new string('A', 101) };
        var queryHtml = new GetSupportTicketsListQuery { SearchTerm = "<script>" };

        Assert.False(_validator.Validate(queryTooLong).IsValid);
        Assert.False(_validator.Validate(queryHtml).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Should_HaveError_When_AccountIdsAreInvalid(long invalidId)
    {
        var querySubmitter = new GetSupportTicketsListQuery { SubmitterAccountId = invalidId };
        var queryHandler = new GetSupportTicketsListQuery { HandlerAccountId = invalidId };

        Assert.False(_validator.Validate(querySubmitter).IsValid);
        Assert.False(_validator.Validate(queryHandler).IsValid);
    }

    [Fact]
    public void Should_BeValid_When_RequestIsValid()
    {
        var query = new GetSupportTicketsListQuery
        {
            PageNumber = 1,
            PageSize = 10,
            Status = "OPEN",
            Priority = "HIGH",
            Category = "ACADEMIC",
            SearchTerm = "PRN211"
        };
        var result = _validator.Validate(query);
        Assert.True(result.IsValid);
    }
}
