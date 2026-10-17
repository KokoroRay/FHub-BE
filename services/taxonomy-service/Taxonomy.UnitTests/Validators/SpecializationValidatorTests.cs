using FluentAssertions;
using Taxonomy.Application.Features.Specializations.Commands.CreateSpecialization;
using Taxonomy.Application.Features.Specializations.Commands.UpdateSpecialization;
using Taxonomy.Application.Features.Specializations.Queries.GetSpecializationsList;
using Xunit;

namespace Taxonomy.UnitTests.Validators;

public class SpecializationValidatorTests
{
    [Fact]
    public void CreateSpecializationCommandValidator_ValidCommand_ShouldNotHaveErrors()
    {
        var validator = new CreateSpecializationCommandValidator();
        var command = new CreateSpecializationCommand(1, "SE_IS", "Information Systems", "Valid Description", true);

        var result = validator.Validate(command);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CreateSpecializationCommandValidator_InvalidMajorId_ShouldHaveError(long majorId)
    {
        var validator = new CreateSpecializationCommandValidator();
        var command = new CreateSpecializationCommand(majorId, "SE_IS", "Information Systems");

        var result = validator.Validate(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateSpecializationCommand.MajorId));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("SpecializationCodeTooLongExceedingThirtyCharactersTotal")]
    [InlineData("SE IS WITH SPACE")]
    [InlineData("SE@IS!")]
    public void CreateSpecializationCommandValidator_InvalidCode_ShouldHaveError(string code)
    {
        var validator = new CreateSpecializationCommandValidator();
        var command = new CreateSpecializationCommand(1, code, "Information Systems");

        var result = validator.Validate(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateSpecializationCommand.SpecializationCode));
    }

    [Fact]
    public void UpdateSpecializationCommandValidator_ValidCommand_ShouldNotHaveErrors()
    {
        var validator = new UpdateSpecializationCommandValidator();
        var command = new UpdateSpecializationCommand(1, "Updated Name", "Desc", true);

        var result = validator.Validate(command);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void UpdateSpecializationCommandValidator_EmptyName_ShouldHaveError()
    {
        var validator = new UpdateSpecializationCommandValidator();
        var command = new UpdateSpecializationCommand(1, "");

        var result = validator.Validate(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateSpecializationCommand.SpecializationName));
    }

    [Fact]
    public void GetSpecializationsListQueryValidator_InvalidPagination_ShouldHaveErrors()
    {
        var validator = new GetSpecializationsListQueryValidator();
        var query = new GetSpecializationsListQuery(PageNumber: 0, PageSize: 150);

        var result = validator.Validate(query);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(GetSpecializationsListQuery.PageNumber));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(GetSpecializationsListQuery.PageSize));
    }
}
