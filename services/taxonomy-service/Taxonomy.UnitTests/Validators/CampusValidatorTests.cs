using FluentAssertions;
using Taxonomy.Application.Features.Campuses.Commands.CreateCampus;
using Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;
using Taxonomy.Application.Features.Campuses.Queries.GetCampusList;
using Xunit;

namespace Taxonomy.UnitTests.Validators;

public class CampusValidatorTests
{
    private readonly CreateCampusCommandValidator _createValidator = new();
    private readonly UpdateCampusCommandValidator _updateValidator = new();
    private readonly GetCampusListQueryValidator _listValidator = new();
    private readonly Taxonomy.Application.Features.Campuses.Queries.GetCampusById.GetCampusByIdQueryValidator _byIdValidator = new();

    [Fact]
    public void CreateCampusCommandValidator_ValidCommand_ShouldNotHaveErrors()
    {
        var command = new CreateCampusCommand
        {
            CampusCode = "HN_01",
            CampusName = "Ha Noi Campus",
            City = "Ha Noi",
            Address = "Hoa Lac",
            Description = "Main campus"
        };

        var result = _createValidator.Validate(command);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void CreateCampusCommandValidator_MissingRequiredFields_ShouldHaveErrors()
    {
        var command = new CreateCampusCommand
        {
            CampusCode = "",
            CampusName = "",
            City = ""
        };

        var result = _createValidator.Validate(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "CampusCode");
        result.Errors.Should().Contain(e => e.PropertyName == "CampusName");
        result.Errors.Should().Contain(e => e.PropertyName == "City");
    }

    [Fact]
    public void CreateCampusCommandValidator_ForbiddenSpecialCharacters_ShouldHaveError()
    {
        var command = new CreateCampusCommand
        {
            CampusCode = "HN#01",
            CampusName = "Ha Noi Campus @ 1",
            City = "Ha Noi!"
        };

        var result = _createValidator.Validate(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "CampusCode");
        result.Errors.Should().Contain(e => e.PropertyName == "CampusName");
        result.Errors.Should().Contain(e => e.PropertyName == "City");
    }

    [Fact]
    public void CreateCampusCommandValidator_HtmlTagsInAddress_ShouldHaveError()
    {
        var command = new CreateCampusCommand
        {
            CampusCode = "HN01",
            CampusName = "Ha Noi Campus",
            City = "Ha Noi",
            Address = "<script>alert('xss')</script>"
        };

        var result = _createValidator.Validate(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Address");
    }

    [Fact]
    public void UpdateCampusCommandValidator_ValidCommand_ShouldNotHaveErrors()
    {
        var command = new UpdateCampusCommand
        {
            CampusId = 1,
            CampusCode = "HN_01",
            CampusName = "Ha Noi Campus",
            City = "Ha Noi",
            Address = "Hoa Lac High Tech Park",
            Description = "Main campus description"
        };

        var result = _updateValidator.Validate(command);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void UpdateCampusCommandValidator_EmptyFieldsAndInvalidChars_ShouldHaveErrors()
    {
        var command = new UpdateCampusCommand
        {
            CampusId = 1,
            CampusCode = "HN#01",
            CampusName = "Ha Noi @ Campus",
            City = "Ha Noi!",
            Address = "<script>alert(1)</script>",
            Description = "<b>bold</b>"
        };

        var result = _updateValidator.Validate(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "CampusCode");
        result.Errors.Should().Contain(e => e.PropertyName == "CampusName");
        result.Errors.Should().Contain(e => e.PropertyName == "City");
        result.Errors.Should().Contain(e => e.PropertyName == "Address");
        result.Errors.Should().Contain(e => e.PropertyName == "Description");
    }

    [Fact]
    public void UpdateCampusCommandValidator_ConsecutiveSpacesAndLeadingTrailing_ShouldHaveErrors()
    {
        var command = new UpdateCampusCommand
        {
            CampusId = 1,
            CampusCode = "HN01",
            CampusName = " Ha Noi  Campus ",
            City = " Ha  Noi ",
            Address = " Address  Spaces ",
            Description = " Description  Spaces "
        };

        var result = _updateValidator.Validate(command);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void UpdateCampusCommandValidator_InvalidId_ShouldHaveError()
    {
        var command = new UpdateCampusCommand
        {
            CampusId = 0,
            CampusCode = "HN01",
            CampusName = "Ha Noi Campus",
            City = "Ha Noi"
        };

        var result = _updateValidator.Validate(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "CampusId");
    }

    [Fact]
    public void GetCampusListQueryValidator_ValidQuery_ShouldNotHaveErrors()
    {
        var query = new GetCampusListQuery
        {
            PageNumber = 1,
            PageSize = 20,
            SearchTerm = "Ha Noi",
            IsActive = true
        };

        var result = _listValidator.Validate(query);
        result.IsValid.Should().BeTrue();

        var queryNoSearch = new GetCampusListQuery
        {
            PageNumber = 1,
            PageSize = 10,
            SearchTerm = null,
            IsActive = null
        };
        var resultNoSearch = _listValidator.Validate(queryNoSearch);
        resultNoSearch.IsValid.Should().BeTrue();
    }

    [Fact]
    public void GetCampusListQueryValidator_InvalidPagination_ShouldHaveErrors()
    {
        var query = new GetCampusListQuery
        {
            PageNumber = 0,
            PageSize = 500
        };

        var result = _listValidator.Validate(query);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "PageNumber");
        result.Errors.Should().Contain(e => e.PropertyName == "PageSize");
    }

    [Fact]
    public void GetCampusListQueryValidator_ExcessiveSearchTermLength_ShouldHaveError()
    {
        var query = new GetCampusListQuery
        {
            PageNumber = 1,
            PageSize = 10,
            SearchTerm = new string('A', 101)
        };

        var result = _listValidator.Validate(query);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "SearchTerm");
    }

    [Fact]
    public void GetCampusListQueryValidator_SearchTermWithHtmlTags_ShouldHaveError()
    {
        var query = new GetCampusListQuery
        {
            PageNumber = 1,
            PageSize = 10,
            SearchTerm = "<script>alert('hack')</script>"
        };

        var result = _listValidator.Validate(query);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "SearchTerm");
    }

    [Fact]
    public void GetCampusByIdQueryValidator_ValidId_ShouldBeValid()
    {
        var query = new Taxonomy.Application.Features.Campuses.Queries.GetCampusById.GetCampusByIdQuery(1);
        var result = _byIdValidator.Validate(query);
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GetCampusByIdQueryValidator_InvalidId_ShouldHaveError(long invalidId)
    {
        var query = new Taxonomy.Application.Features.Campuses.Queries.GetCampusById.GetCampusByIdQuery(invalidId);
        var result = _byIdValidator.Validate(query);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "CampusId");
    }
}
