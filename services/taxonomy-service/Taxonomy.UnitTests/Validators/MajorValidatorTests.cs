using FluentAssertions;
using Taxonomy.Application.Features.Majors.Commands.CreateMajor;
using Taxonomy.Application.Features.Majors.Commands.UpdateMajor;
using Taxonomy.Application.Features.Majors.Queries.GetMajorsList;
using Xunit;

namespace Taxonomy.UnitTests.Validators;

public class MajorValidatorTests
{
    private readonly CreateMajorCommandValidator _createValidator = new();
    private readonly UpdateMajorCommandValidator _updateValidator = new();
    private readonly GetMajorsListQueryValidator _listValidator = new();

    #region CreateMajorCommandValidator Tests

    [Fact]
    public void CreateMajorCommandValidator_ValidCommand_ShouldPassValidation()
    {
        // Arrange
        var command = new CreateMajorCommand(
            MajorCode: "SE_01",
            MajorName: "Software Engineering",
            Description: "Software Engineering specialization",
            IsActive: true
        );

        // Act
        var result = _createValidator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void CreateMajorCommandValidator_EmptyFields_ShouldFailValidation()
    {
        // Arrange
        var command = new CreateMajorCommand(
            MajorCode: "",
            MajorName: ""
        );

        // Act
        var result = _createValidator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "MajorCode");
        result.Errors.Should().Contain(e => e.PropertyName == "MajorName");
    }

    [Fact]
    public void CreateMajorCommandValidator_InvalidCodeFormat_ShouldFailValidation()
    {
        // Arrange
        var command = new CreateMajorCommand(
            MajorCode: "SE 01 with spaces!",
            MajorName: "Software Engineering"
        );

        // Act
        var result = _createValidator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "MajorCode" && e.ErrorMessage.Contains("alphanumeric"));
    }

    [Fact]
    public void CreateMajorCommandValidator_ExceedingLengthLimits_ShouldFailValidation()
    {
        // Arrange
        var command = new CreateMajorCommand(
            MajorCode: new string('A', 35),
            MajorName: new string('B', 205),
            Description: new string('C', 1005)
        );

        // Act
        var result = _createValidator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "MajorCode");
        result.Errors.Should().Contain(e => e.PropertyName == "MajorName");
        result.Errors.Should().Contain(e => e.PropertyName == "Description");
    }

    #endregion

    #region UpdateMajorCommandValidator Tests

    [Fact]
    public void UpdateMajorCommandValidator_ValidCommand_ShouldPassValidation()
    {
        // Arrange
        var command = new UpdateMajorCommand(
            MajorId: 1,
            MajorName: "Updated Software Engineering",
            Description: "Updated description",
            IsActive: true
        );

        // Act
        var result = _updateValidator.Validate(command);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void UpdateMajorCommandValidator_InvalidMajorId_ShouldFailValidation(int invalidId)
    {
        // Arrange
        var command = new UpdateMajorCommand(
            MajorId: invalidId,
            MajorName: "Software Engineering"
        );

        // Act
        var result = _updateValidator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "MajorId");
    }

    [Fact]
    public void UpdateMajorCommandValidator_EmptyMajorName_ShouldFailValidation()
    {
        // Arrange
        var command = new UpdateMajorCommand(
            MajorId: 1,
            MajorName: ""
        );

        // Act
        var result = _updateValidator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "MajorName");
    }

    [Fact]
    public void UpdateMajorCommandValidator_ExceedingLengthLimits_ShouldFailValidation()
    {
        // Arrange
        var command = new UpdateMajorCommand(
            MajorId: 1,
            MajorName: new string('A', 205),
            Description: new string('B', 1005)
        );

        // Act
        var result = _updateValidator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "MajorName");
        result.Errors.Should().Contain(e => e.PropertyName == "Description");
    }

    #endregion

    #region GetMajorsListQueryValidator Tests

    [Fact]
    public void GetMajorsListQueryValidator_ValidQuery_ShouldPassValidation()
    {
        // Arrange
        var query = new GetMajorsListQuery(1, 20, "SE", true);

        // Act
        var result = _listValidator.Validate(query);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void GetMajorsListQueryValidator_InvalidPagination_ShouldFailValidation(int pageNumber, int pageSize)
    {
        // Arrange
        var query = new GetMajorsListQuery(pageNumber, pageSize, null, null);

        // Act
        var result = _listValidator.Validate(query);

        // Assert
        result.IsValid.Should().BeFalse();
    }

    #endregion
}
