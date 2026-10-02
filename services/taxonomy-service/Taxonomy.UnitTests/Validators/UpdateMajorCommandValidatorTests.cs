using FluentValidation.TestHelper;
using Taxonomy.Application.Features.Majors.Commands.UpdateMajor;
using Xunit;

namespace Taxonomy.UnitTests.Validators;

public class UpdateMajorCommandValidatorTests
{
    private readonly UpdateMajorCommandValidator _validator;

    public UpdateMajorCommandValidatorTests()
    {
        _validator = new UpdateMajorCommandValidator();
    }

    [Fact]
    public void Validate_ValidCommand_ShouldNotHaveAnyErrors()
    {
        // Arrange
        var command = new UpdateMajorCommand
        {
            MajorId = 1,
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
    public void Validate_InvalidMajorId_ShouldHaveValidationError()
    {
        // Arrange
        var command = new UpdateMajorCommand
        {
            MajorId = 0,
            MajorCode = "SE",
            MajorName = "Software Engineering"
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.MajorId)
            .WithErrorMessage("MajorId must be greater than 0.");
    }
}
