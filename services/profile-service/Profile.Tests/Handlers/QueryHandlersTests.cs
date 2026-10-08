using Moq;
using Profile.Application.Features.Queries;
using Profile.Application.Interfaces;
using Profile.Domain.Entities;
using Profile.Domain.Exceptions;

namespace Profile.Tests.Handlers;

public class QueryHandlersTests
{
    private readonly Mock<IUserProfileRepository> _repoMock;

    public QueryHandlersTests()
    {
        _repoMock = new Mock<IUserProfileRepository>();
    }

    [Fact]
    public async Task GetPublicProfile_ReturnsProfile_WhenPublic()
    {
        // Arrange
        long targetId = 1;
        _repoMock.Setup(x => x.GetByUserIdAsync(targetId, It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new UserProfile { UserId = targetId, ProfileVisibility = "PUBLIC", DisplayName = "Test" });
                 
        var handler = new GetPublicProfileQueryHandler(_repoMock.Object);
        var query = new GetPublicProfileQuery(targetId, 2);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Test", result.DisplayName);
    }

    [Fact]
    public async Task GetPublicProfile_ThrowsForbidden_WhenPrivateAndNotOwner()
    {
        // Arrange
        long targetId = 1;
        _repoMock.Setup(x => x.GetByUserIdAsync(targetId, It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new UserProfile { UserId = targetId, ProfileVisibility = "PRIVATE" });

        var handler = new GetPublicProfileQueryHandler(_repoMock.Object);
        var query = new GetPublicProfileQuery(targetId, 2);

        // Act & Assert
        await Assert.ThrowsAsync<ProfileForbiddenException>(() => handler.Handle(query, CancellationToken.None));
    }

    [Fact]
    public async Task GetUserPreferences_ReturnsPreferences()
    {
        // Arrange
        long userId = 1;
        _repoMock.Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new UserProfile { UserId = userId, ProfileVisibility = "PRIVATE", ShowVoteHistory = true });

        var handler = new GetUserPreferencesQueryHandler(_repoMock.Object);
        var query = new GetUserPreferencesQuery(userId);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("PRIVATE", result.ProfileVisibility);
        Assert.True(result.ShowVoteHistory);
    }
}
