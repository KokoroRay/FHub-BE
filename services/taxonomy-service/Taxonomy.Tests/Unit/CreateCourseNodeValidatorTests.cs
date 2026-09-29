using FluentAssertions;
using Taxonomy.Application.Features.Commands.CourseNodes;
using Taxonomy.Application.Validators.CourseNodes;
using Xunit;

namespace Taxonomy.Tests.Unit;

public sealed class CreateCourseNodeValidatorTests
{
    private readonly CreateCourseNodeValidator _validator = new();

    [Theory]
    [InlineData("PRN231", "Web API", null, null, true)]
    [InlineData("SWP-391", "Software Project", "Description", (short)3, false)]
    [InlineData("MAT_101", "Mathematics", null, (short)20, true)]
    public async Task Validate_ValidCommand_PassesValidation(
        string code, string name, string? desc, short? credits, bool isActive)
    {
        var command = new CreateCourseNodeCommand(code, name, desc, credits, isActive);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_EmptyCourseCode_FailsWithRequiredError()
    {
        var command = new CreateCourseNodeCommand("", "Valid Name", null, null, true);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "CourseCode");
    }

    [Fact]
    public async Task Validate_CourseCodeTooLong_FailsWithMaxLengthError()
    {
        var command = new CreateCourseNodeCommand(new string('A', 31), "Name", null, null, true);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "CourseCode");
    }

    [Theory]
    [InlineData("PRN 231")]    // Space not allowed
    [InlineData("PRN@231")]   // @ not allowed
    [InlineData("PRN#231")]   // # not allowed
    public async Task Validate_InvalidCourseCodeFormat_FailsWithPatternError(string code)
    {
        var command = new CreateCourseNodeCommand(code, "Name", null, null, true);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "CourseCode");
    }

    [Fact]
    public async Task Validate_EmptyCourseName_FailsWithRequiredError()
    {
        var command = new CreateCourseNodeCommand("PRN231", "", null, null, true);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "CourseName");
    }

    [Fact]
    public async Task Validate_CourseNameTooLong_FailsWithMaxLengthError()
    {
        var command = new CreateCourseNodeCommand("PRN231", new string('A', 301), null, null, true);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "CourseName");
    }

    [Fact]
    public async Task Validate_DescriptionTooLong_FailsWithMaxLengthError()
    {
        var command = new CreateCourseNodeCommand("PRN231", "Name", new string('A', 2001), null, true);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Description");
    }

    [Theory]
    [InlineData((short)0)]
    [InlineData((short)21)]
    [InlineData((short)-1)]
    public async Task Validate_CreditCountOutOfRange_FailsValidation(short credits)
    {
        var command = new CreateCourseNodeCommand("PRN231", "Name", null, credits, true);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "CreditCount");
    }

    [Fact]
    public async Task Validate_NullCreditCount_PassesValidation()
    {
        var command = new CreateCourseNodeCommand("PRN231", "Name", null, null, true);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeTrue();
    }
}
