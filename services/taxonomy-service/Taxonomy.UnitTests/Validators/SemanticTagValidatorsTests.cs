using FluentAssertions;
using Taxonomy.Application.Features.SemanticTags.Commands.CreateSemanticTag;
using Taxonomy.Application.Features.SemanticTags.Commands.MergeSemanticTags;
using Taxonomy.Application.Features.SemanticTags.Commands.UpdateSemanticTag;
using Xunit;

namespace Taxonomy.UnitTests.Validators;

public class SemanticTagValidatorsTests
{
    [Fact]
    public void CreateSemanticTagCommandValidator_ValidCommand_ShouldPass()
    {
        var validator = new CreateSemanticTagCommandValidator();
        var command = new CreateSemanticTagCommand("csharp", "C# Language", false, "ACTIVE", 1);

        var result = validator.Validate(command);
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void CreateSemanticTagCommandValidator_EmptyTagName_ShouldFail(string? name)
    {
        var validator = new CreateSemanticTagCommandValidator();
        var command = new CreateSemanticTagCommand(name!, "Desc", false, "ACTIVE", 1);

        var result = validator.Validate(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateSemanticTagCommand.TagName));
    }

    [Fact]
    public void CreateSemanticTagCommandValidator_InvalidStatus_ShouldFail()
    {
        var validator = new CreateSemanticTagCommandValidator();
        var command = new CreateSemanticTagCommand("csharp", "Desc", false, "INVALID_STATUS", 1);

        var result = validator.Validate(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateSemanticTagCommand.Status));
    }

    [Fact]
    public void UpdateSemanticTagCommandValidator_ValidCommand_ShouldPass()
    {
        var validator = new UpdateSemanticTagCommandValidator();
        var command = new UpdateSemanticTagCommand(10, "golang", "Go Programming", "ACTIVE", 1);

        var result = validator.Validate(command);
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void UpdateSemanticTagCommandValidator_InvalidId_ShouldFail(long id)
    {
        var validator = new UpdateSemanticTagCommandValidator();
        var command = new UpdateSemanticTagCommand(id, "golang", "Desc", "ACTIVE", 1);

        var result = validator.Validate(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateSemanticTagCommand.SemanticTagId));
    }

    [Fact]
    public void MergeSemanticTagsCommandValidator_ValidCommand_ShouldPass()
    {
        var validator = new MergeSemanticTagsCommandValidator();
        var command = new MergeSemanticTagsCommand(1, new List<long> { 2, 3 }, 1);

        var result = validator.Validate(command);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void MergeSemanticTagsCommandValidator_DestinationInSource_ShouldFail()
    {
        var validator = new MergeSemanticTagsCommandValidator();
        var command = new MergeSemanticTagsCommand(1, new List<long> { 1, 2 }, 1);

        var result = validator.Validate(command);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void MergeSemanticTagsCommandValidator_EmptySource_ShouldFail()
    {
        var validator = new MergeSemanticTagsCommandValidator();
        var command = new MergeSemanticTagsCommand(1, new List<long>(), 1);

        var result = validator.Validate(command);
        result.IsValid.Should().BeFalse();
    }
}
