using FluentAssertions;
using Taxonomy.Application.Common;
using Taxonomy.Application.DTOs.Common;
using Xunit;

namespace Taxonomy.UnitTests.Application;

public class ApiResponseAndCommonTests
{
    [Fact]
    public void ApiResponse_Generics_Methods_ShouldSetPropertiesProperly()
    {
        var ok = ApiResponse<string>.Ok("hello", "Success message");
        ok.Success.Should().BeTrue();
        ok.Data.Should().Be("hello");
        ok.Message.Should().Be("Success message");

        var created = ApiResponse<int>.Created(42, "Created item");
        created.Success.Should().BeTrue();
        created.Data.Should().Be(42);

        var failSingle = ApiResponse<string>.Fail("Single fail", "Error detail");
        failSingle.Success.Should().BeFalse();
        failSingle.Message.Should().Be("Single fail");
        failSingle.Errors.Should().Contain("Error detail");

        var failList = ApiResponse<string>.Fail("Multi fail", new[] { "E1", "E2" });
        failList.Success.Should().BeFalse();
        failList.Errors.Should().HaveCount(2);

        var failNull = ApiResponse<string>.Fail("Fail with null errors", (IEnumerable<string>?)null);
        failNull.Success.Should().BeFalse();
        failNull.Errors.Should().BeNull();
    }

    [Fact]
    public void ApiResponse_NonGeneric_Methods_ShouldSetPropertiesProperly()
    {
        var ok = ApiResponse.Ok("Operation succeeded");
        ok.Success.Should().BeTrue();
        ok.Message.Should().Be("Operation succeeded");

        var failSingle = ApiResponse.Fail("Failed", "Single error");
        failSingle.Success.Should().BeFalse();
        failSingle.Message.Should().Be("Failed");
        failSingle.Errors.Should().Contain("Single error");

        var failMulti = ApiResponse.Fail("Failed multi", new[] { "E1", "E2" });
        failMulti.Success.Should().BeFalse();
        failMulti.Errors.Should().HaveCount(2);

        var failNull = ApiResponse.Fail("Failed null", (IEnumerable<string>?)null);
        failNull.Success.Should().BeFalse();
        failNull.Errors.Should().BeNull();
    }

    [Fact]
    public void PagedResult_PagingCalculations_ShouldBeAccurate()
    {
        var items = new List<string> { "item1", "item2" };
        var paged = PagedResult<string>.Create(items, totalCount: 25, pageNumber: 2, pageSize: 10);

        paged.TotalCount.Should().Be(25);
        paged.PageNumber.Should().Be(2);
        paged.PageSize.Should().Be(10);
        paged.TotalPages.Should().Be(3);
        paged.HasPreviousPage.Should().BeTrue();
        paged.HasNextPage.Should().BeTrue();

        var firstPage = PagedResult<string>.Create(items, totalCount: 2, pageNumber: 1, pageSize: 10);
        firstPage.HasPreviousPage.Should().BeFalse();
        firstPage.HasNextPage.Should().BeFalse();

        var empty = PagedResult<string>.Empty(1, 20);
        empty.TotalCount.Should().Be(0);
        empty.Items.Should().BeEmpty();

        var zeroPageSize = PagedResult<string>.Create(items, totalCount: 10, pageNumber: 1, pageSize: 0);
        zeroPageSize.TotalPages.Should().Be(0);
    }

    [Fact]
    public void LegacyPagedResult_ShouldFunctionProperly()
    {
        var legacyEmpty = new Taxonomy.Application.DTOs.PagedResult<string>();
        legacyEmpty.Items.Should().BeEmpty();

        var legacyWithItems = new Taxonomy.Application.DTOs.PagedResult<string>(
            new[] { "a", "b" },
            totalCount: 20,
            pageNumber: 2,
            pageSize: 5);

        legacyWithItems.TotalPages.Should().Be(4);
        legacyWithItems.HasPreviousPage.Should().BeTrue();
        legacyWithItems.HasNextPage.Should().BeTrue();
    }

    [Theory]
    [InlineData("  CSharp .NET  ", "csharp-dot-net")]
    [InlineData("Đại Học FPT", "dai-hoc-fpt")]
    [InlineData("React.JS & Node.JS", "react-js-node-js")]
    [InlineData("C#", "c-sharp")]
    [InlineData("C++", "c-plus-plus")]
    [InlineData("F#", "f-sharp")]
    [InlineData("---test---", "test")]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    public void TagNormalizationHelper_Normalize_ShouldHandleAccentsAndSpecialChars(string? input, string expected)
    {
        var result = TagNormalizationHelper.Normalize(input ?? "");
        result.Should().Be(expected);
    }
}
