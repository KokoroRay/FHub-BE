using FluentValidation;
using Profile.Application.Features.Commands;
using Profile.Application.Validators;

namespace Profile.Tests.Validators;

public sealed class UpdatePersonalInfoValidatorTests
{
    private readonly IValidator<UpdatePersonalInfoCommand> _validator = new UpdatePersonalInfoValidator();

    [Fact]
    public async Task Should_Pass_WithValidData()
    {
        var cmd = new UpdatePersonalInfoCommand(1, "Nick", "Bio test", "https://example.com/avatar.png",
            new List<LinkRequest> { new("GitHub", "https://github.com/test", 1) });
        var result = await _validator.ValidateAsync(cmd);
        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Should_Fail_WhenBioTooLong()
    {
        var cmd = new UpdatePersonalInfoCommand(1, null, new string('x', 1001), null, new List<LinkRequest>());
        var result = await _validator.ValidateAsync(cmd);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Bio");
    }

    [Fact]
    public async Task Should_Fail_WhenAvatarUrlInvalid()
    {
        var cmd = new UpdatePersonalInfoCommand(1, null, null, "not-a-url", new List<LinkRequest>());
        var result = await _validator.ValidateAsync(cmd);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "AvatarUrl");
    }

    [Fact]
    public async Task Should_Fail_WhenLinkUrlInvalid()
    {
        var cmd = new UpdatePersonalInfoCommand(1, null, null, null,
            new List<LinkRequest> { new("GitHub", "bad-url", 0) });
        var result = await _validator.ValidateAsync(cmd);
        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task Should_Fail_WhenMoreThan10Links()
    {
        var links = Enumerable.Range(1, 11)
            .Select(i => new LinkRequest($"Platform{i}", $"https://example.com/{i}", i))
            .ToList();
        var cmd = new UpdatePersonalInfoCommand(1, null, null, null, links);
        var result = await _validator.ValidateAsync(cmd);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Links");
    }
}

public sealed class UpdateAcademicInfoValidatorTests
{
    private readonly IValidator<UpdateAcademicInfoCommand> _validator = new UpdateAcademicInfoValidator();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Should_Fail_WhenSpecializationIdNotPositive(long specializationId)
    {
        var cmd = new UpdateAcademicInfoCommand(1, null, null, specializationId, null, null);
        var result = await _validator.ValidateAsync(cmd);
        Assert.Contains(result.Errors, e => e.PropertyName == "SpecializationId");
    }

    [Fact]
    public async Task Should_Pass_WithNullValues()
    {
        var cmd = new UpdateAcademicInfoCommand(1, null, null, null, null, null);
        var result = await _validator.ValidateAsync(cmd);
        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Should_Fail_WhenSemesterOutOfRange()
    {
        var cmd = new UpdateAcademicInfoCommand(1, null, null, null, 13, null);
        var result = await _validator.ValidateAsync(cmd);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "CurrentSemester");
    }

    [Fact]
    public async Task Should_Fail_WhenCampusIdNegative()
    {
        var cmd = new UpdateAcademicInfoCommand(1, -1L, null, null, null, null);
        var result = await _validator.ValidateAsync(cmd);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "CampusId");
    }

    [Fact]
    public async Task Should_Pass_WhenAllValuesValid()
    {
        var cmd = new UpdateAcademicInfoCommand(1, 5, 3, null, 6, 2026);
        var result = await _validator.ValidateAsync(cmd);
        Assert.True(result.IsValid);
    }
}

public sealed class UpdatePrivacySettingsValidatorTests
{
    private readonly IValidator<UpdatePrivacySettingsCommand> _validator = new UpdatePrivacySettingsValidator();

    [Theory]
    [InlineData("PUBLIC")]
    [InlineData("PRIVATE")]
    [InlineData("CONNECTIONS_ONLY")]
    public async Task Should_Pass_WithValidVisibility(string visibility)
    {
        var cmd = new UpdatePrivacySettingsCommand(1, visibility, false, true, true);
        var result = await _validator.ValidateAsync(cmd);
        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Should_Fail_WithInvalidVisibility()
    {
        var cmd = new UpdatePrivacySettingsCommand(1, "UNKNOWN", false, true, true);
        var result = await _validator.ValidateAsync(cmd);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "ProfileVisibility");
    }

    [Fact]
    public async Task Should_Fail_WhenVisibilityEmpty()
    {
        var cmd = new UpdatePrivacySettingsCommand(1, "", false, true, true);
        var result = await _validator.ValidateAsync(cmd);
        Assert.False(result.IsValid);
    }
}

public sealed class UpdateFeedPreferencesValidatorTests
{
    private readonly IValidator<UpdateFeedPreferencesCommand> _validator = new UpdateFeedPreferencesValidator();

    [Fact]
    public async Task Should_Pass_WithValidJson()
    {
        var cmd = new UpdateFeedPreferencesCommand(1, """{"articles": 0.8, "questions": 0.5}""");
        var result = await _validator.ValidateAsync(cmd);
        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Should_Fail_WithInvalidJson()
    {
        var cmd = new UpdateFeedPreferencesCommand(1, "not valid json{");
        var result = await _validator.ValidateAsync(cmd);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "FeedPreferenceJson");
    }

    [Fact]
    public async Task Should_Fail_WhenEmpty()
    {
        var cmd = new UpdateFeedPreferencesCommand(1, "");
        var result = await _validator.ValidateAsync(cmd);
        Assert.False(result.IsValid);
    }
}

public sealed class AddMutedTagValidatorTests
{
    private readonly IValidator<AddMutedTagCommand> _validator = new AddMutedTagValidator();

    [Fact]
    public async Task Should_Pass_WithPositiveTagId()
    {
        var cmd = new AddMutedTagCommand(1, 42);
        var result = await _validator.ValidateAsync(cmd);
        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Should_Fail_WhenTagIdIsZero()
    {
        var cmd = new AddMutedTagCommand(1, 0);
        var result = await _validator.ValidateAsync(cmd);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "SemanticTagId");
    }

    [Fact]
    public async Task Should_Fail_WhenTagIdNegative()
    {
        var cmd = new AddMutedTagCommand(1, -5);
        var result = await _validator.ValidateAsync(cmd);
        Assert.False(result.IsValid);
    }
}

public sealed class CreateDataExportRequestValidatorTests
{
    private readonly IValidator<CreateDataExportRequestCommand> _validator = new CreateDataExportRequestValidator();

    [Theory]
    [InlineData("JSON")]
    [InlineData("CSV")]
    public async Task Should_Pass_WithValidFormat(string format)
    {
        var cmd = new CreateDataExportRequestCommand(1, format);
        var result = await _validator.ValidateAsync(cmd);
        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Should_Fail_WithInvalidFormat()
    {
        var cmd = new CreateDataExportRequestCommand(1, "XML");
        var result = await _validator.ValidateAsync(cmd);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "ExportFormat");
    }

    [Fact]
    public async Task Should_Fail_WhenFormatEmpty()
    {
        var cmd = new CreateDataExportRequestCommand(1, "");
        var result = await _validator.ValidateAsync(cmd);
        Assert.False(result.IsValid);
    }
}
