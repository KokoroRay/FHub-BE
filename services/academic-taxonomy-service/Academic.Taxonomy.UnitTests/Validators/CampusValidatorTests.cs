using Academic.Taxonomy.Application.Features.Campuses.Commands.CreateCampus;
using Academic.Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;
using FluentValidation.TestHelper;
using Xunit;

namespace Academic.Taxonomy.UnitTests.Validators;

public class CampusValidatorTests
{
    private readonly CreateCampusCommandValidator _createValidator = new();
    private readonly UpdateCampusCommandValidator _updateValidator = new();

    // ============================================================
    // Create Validator Tests
    // ============================================================

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void CreateValidator_ShouldHaveError_WhenCampusCodeIsEmpty(string? invalidCode)
    {
        var command = new CreateCampusCommand(invalidCode!, "FPT Saigon", null);
        var result = _createValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.CampusCode);
    }

    [Fact]
    public void CreateValidator_ShouldHaveError_WhenCampusCodeExceeds20Chars()
    {
        var longCode = new string('A', 21);
        var command = new CreateCampusCommand(longCode, "FPT Saigon", null);
        var result = _createValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.CampusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void CreateValidator_ShouldHaveError_WhenCampusNameIsEmpty(string? invalidName)
    {
        var command = new CreateCampusCommand("FPTHCM", invalidName!, null);
        var result = _createValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.CampusName);
    }

    [Fact]
    public void CreateValidator_ShouldHaveError_WhenCampusNameExceeds150Chars()
    {
        var longName = new string('A', 151);
        var command = new CreateCampusCommand("FPTHCM", longName, null);
        var result = _createValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.CampusName);
    }

    [Fact]
    public void CreateValidator_ShouldNotHaveError_WhenCommandIsValid()
    {
        var command = new CreateCampusCommand("FPTHCM", "FPT Quy Nhon", "123 Nguyen Van Linh");
        var result = _createValidator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    // ============================================================
    // Update Validator Tests
    // ============================================================

    [Fact]
    public void UpdateValidator_ShouldHaveError_WhenCampusIdIsZeroOrNegative()
    {
        var command = new UpdateCampusCommand(0, "CODE", "Valid Name", null, true);
        var result = _updateValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.CampusId);
    }

    [Fact]
    public void UpdateValidator_ShouldHaveError_WhenCampusCodeExceeds20Chars()
    {
        var longCode = new string('A', 21);
        var command = new UpdateCampusCommand(1, longCode, "Valid Name", null, true);
        var result = _updateValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.CampusCode);
    }

    [Fact]
    public void UpdateValidator_ShouldHaveError_WhenCampusNameExceeds150Chars()
    {
        var longName = new string('A', 151);
        var command = new UpdateCampusCommand(1, "CODE", longName, null, true);
        var result = _updateValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.CampusName);
    }

    [Fact]
    public void UpdateValidator_ShouldNotHaveError_WhenCommandIsValid()
    {
        var command = new UpdateCampusCommand(1, "FPTHCM", "FPT Ho Chi Minh", "Lô E2a-7 Đường D1", true);
        var result = _updateValidator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }
}
