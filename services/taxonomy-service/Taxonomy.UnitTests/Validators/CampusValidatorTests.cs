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
}
