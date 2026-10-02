using FluentValidation.TestHelper;
using Taxonomy.Application.Features.Majors.Commands.CreateMajor;
using Xunit;

namespace Taxonomy.UnitTests.Validators;

public class CreateMajorCommandValidatorTests
{
    private readonly CreateMajorCommandValidator _validator;

    public CreateMajorCommandValidatorTests()
    {
        _validator = new CreateMajorCommandValidator();
    }

    [Fact]
    public void Validate_ValidCommand_ShouldNotHaveAnyErrors()
    {
        // Arrange
        var command = new CreateMajorCommand
        {
            MajorCode = "SE",
            MajorName = "Software Engineering",
            Description = "Valid Description",
            IsActive = true
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_EmptyMajorCode_ShouldHaveValidationError()
    {
        // Arrange
        var command = new CreateMajorCommand
        {
            MajorCode = "",
            MajorName = "Software Engineering"
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.MajorCode)
            .WithErrorMessage("MajorCode is required.");
    }

    [Fact]
    public void Validate_InvalidMajorCodeFormat_ShouldHaveValidationError()
    {
        // Arrange
        var command = new CreateMajorCommand
        {
            MajorCode = "SE 101 @!",
            MajorName = "Software Engineering"
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.MajorCode)
            .WithErrorMessage("MajorCode can only contain alphanumeric characters, hyphens, and underscores.");
    }

    [Fact]
    public void Validate_EmptyMajorName_ShouldHaveValidationError()
    {
        // Arrange
        var command = new CreateMajorCommand
        {
            MajorCode = "SE",
            MajorName = ""
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.MajorName)
            .WithErrorMessage("MajorName is required.");
    }
}
