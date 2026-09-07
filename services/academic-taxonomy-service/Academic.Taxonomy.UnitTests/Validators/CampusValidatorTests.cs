using Academic.Taxonomy.Application.Features.Campuses.Commands.CreateCampus;
using Academic.Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;
using FluentValidation.TestHelper;
using Xunit;

namespace Academic.Taxonomy.UnitTests.Validators;

public class CampusValidatorTests
{
    private readonly CreateCampusCommandValidator _createValidator = new();
    private readonly UpdateCampusCommandValidator _updateValidator = new();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void CreateValidator_ShouldHaveError_WhenCampusNameIsEmpty(string? invalidName)
    {
        var command = new CreateCampusCommand(invalidName);
        var result = _createValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.CampusName);
    }

    [Fact]
    public void CreateValidator_ShouldHaveError_WhenCampusNameExceeds255Chars()
    {
        var longName = new string('A', 256);
        var command = new CreateCampusCommand(longName);
        var result = _createValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.CampusName);
    }

    [Fact]
    public void CreateValidator_ShouldNotHaveError_WhenCampusNameIsValid()
    {
        var command = new CreateCampusCommand("FPT Quy Nhon");
        var result = _createValidator.TestValidate(command);
        result.ShouldNotHaveValidationErrorFor(c => c.CampusName);
    }

    [Fact]
    public void UpdateValidator_ShouldHaveError_WhenCampusIdIsZeroOrNegative()
    {
        var command = new UpdateCampusCommand(0, "Valid Name");
        var result = _updateValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.CampusId);
    }
}
