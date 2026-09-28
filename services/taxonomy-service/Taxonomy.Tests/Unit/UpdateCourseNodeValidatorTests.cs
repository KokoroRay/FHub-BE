using FluentAssertions;
using Taxonomy.Application.Features.Commands.CourseNodes;
using Taxonomy.Application.Validators.CourseNodes;
using Xunit;

namespace Taxonomy.Tests.Unit;

public sealed class UpdateCourseNodeValidatorTests
{
    private readonly UpdateCourseNodeValidator _validator = new();

    [Fact]
    public async Task Validate_ValidCommand_PassesValidation()
    {
        var command = new UpdateCourseNodeCommand(1, "Updated Name", "New description", 3, true);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Validate_InvalidCourseNodeId_FailsValidation(long id)
    {
        var command = new UpdateCourseNodeCommand(id, "Name", null, null, true);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "CourseNodeId");
    }

    [Fact]
    public async Task Validate_EmptyCourseName_FailsValidation()
    {
        var command = new UpdateCourseNodeCommand(1, "", null, null, true);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "CourseName");
    }

    [Fact]
    public async Task Validate_CourseNameTooLong_FailsValidation()
    {
        var command = new UpdateCourseNodeCommand(1, new string('X', 301), null, null, true);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData((short)0)]
    [InlineData((short)21)]
    public async Task Validate_CreditCountOutOfRange_FailsValidation(short credits)
    {
        var command = new UpdateCourseNodeCommand(1, "Name", null, credits, true);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validate_NullCreditCount_PassesValidation()
    {
        var command = new UpdateCourseNodeCommand(1, "Name", null, null, false);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_DescriptionTooLong_FailsValidation()
    {
        var command = new UpdateCourseNodeCommand(1, "Name", new string('A', 2001), null, true);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Description");
    }
}
