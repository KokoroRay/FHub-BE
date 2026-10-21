using AutoMapper;
using Moq;
using Profile.Application.Features.Commands;
using Profile.Application.Interfaces;
using Profile.Domain.Entities;
using Profile.Domain.Exceptions;
using Profile.Tests.Helpers;

namespace Profile.Tests.Handlers;

public sealed class UpdateFeedPreferencesHandlerTests
{
    private readonly Mock<IUserProfileRepository> _profileRepoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private UpdateFeedPreferencesHandler CreateHandler() =>
        new(_profileRepoMock.Object, _mapper);

    private static UserProfile MakeProfile() => new() { ProfileId = 10, UserId = 1, FullName = "Test" };

    [Fact]
    public async Task Handle_UpdatesFeedPreferenceJson_Successfully()
    {
        var profile = MakeProfile();
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(profile);
        _profileRepoMock.Setup(r => r.GetByProfileIdWithDetailsAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(profile);
        _profileRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateHandler().Handle(new UpdateFeedPreferencesCommand(1, "{\"tags\":[1,2]}"), CancellationToken.None);

        Assert.Equal("{\"tags\":[1,2]}", profile.FeedPreferenceJson);
        Assert.NotNull(result);
    }

    [Fact]
    public async Task Handle_ThrowsNotFound_WhenUserIdMissing()
    {
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((UserProfile?)null);

        await Assert.ThrowsAsync<ProfileNotFoundException>(() =>
            CreateHandler().Handle(new UpdateFeedPreferencesCommand(99, "{}"), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsNotFound_WhenDetailsMissing()
    {
        var profile = MakeProfile();
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(profile);
        _profileRepoMock.Setup(r => r.GetByProfileIdWithDetailsAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync((UserProfile?)null);

        await Assert.ThrowsAsync<ProfileNotFoundException>(() =>
            CreateHandler().Handle(new UpdateFeedPreferencesCommand(1, "{}"), CancellationToken.None));
    }
}

public sealed class UpdatePrivacySettingsHandlerTests
{
    private readonly Mock<IUserProfileRepository> _profileRepoMock = new();
    private readonly IMapper _mapper = MapperHelper.Create();

    private UpdatePrivacySettingsHandler CreateHandler() =>
        new(_profileRepoMock.Object, _mapper);

    private static UserProfile MakeProfile() => new() { ProfileId = 10, UserId = 1, FullName = "Test", ProfileVisibility = "PUBLIC" };

    [Fact]
    public async Task Handle_UpdatesPrivacySettings_Successfully()
    {
        var profile = MakeProfile();
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(profile);
        _profileRepoMock.Setup(r => r.GetByProfileIdWithDetailsAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(profile);
        _profileRepoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var cmd = new UpdatePrivacySettingsCommand(1, "PRIVATE", false, true, false);
        var result = await CreateHandler().Handle(cmd, CancellationToken.None);

        Assert.Equal("PRIVATE", profile.ProfileVisibility);
        Assert.False(profile.AllowSearchEngineIndexing);
        Assert.True(profile.ShowVoteHistory);
        Assert.False(profile.ShowContributionHistory);
        Assert.NotNull(result);
    }

    [Fact]
    public async Task Handle_ThrowsArgumentException_WhenInvalidVisibility()
    {
        var cmd = new UpdatePrivacySettingsCommand(1, "INVALID_VISIBILITY", false, true, false);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateHandler().Handle(cmd, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsNotFound_WhenUserIdMissing()
    {
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((UserProfile?)null);

        var cmd = new UpdatePrivacySettingsCommand(99, "PUBLIC", true, true, true);
        await Assert.ThrowsAsync<ProfileNotFoundException>(() =>
            CreateHandler().Handle(cmd, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ThrowsNotFound_WhenDetailsMissing()
    {
        var profile = MakeProfile();
        _profileRepoMock.Setup(r => r.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(profile);
        _profileRepoMock.Setup(r => r.GetByProfileIdWithDetailsAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync((UserProfile?)null);

        var cmd = new UpdatePrivacySettingsCommand(1, "PUBLIC", true, true, true);
        await Assert.ThrowsAsync<ProfileNotFoundException>(() =>
            CreateHandler().Handle(cmd, CancellationToken.None));
    }
}
