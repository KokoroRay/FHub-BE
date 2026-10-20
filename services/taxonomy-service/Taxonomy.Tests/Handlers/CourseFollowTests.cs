using Moq;
using Taxonomy.Application.DTOs.Courses;
using Taxonomy.Application.Features.Commands.Courses;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Xunit;

namespace Taxonomy.Tests.Handlers;

public class CourseFollowTests
{
    private readonly Mock<ICourseNodeRepository> _repoMock;

    public CourseFollowTests()
    {
        _repoMock = new Mock<ICourseNodeRepository>();
    }

    [Fact]
    public async Task FollowCourse_NewFollower_Success_ReturnsMsg28()
    {
        // Arrange
        var handler = new FollowCourseCommandHandler(_repoMock.Object);
        var command = new FollowCourseCommand(CourseId: 10, UserId: 100);

        var course = new CourseNode { CourseNodeId = 10, CourseCode = "PRN211", IsActive = true };
        _repoMock.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        _repoMock.Setup(r => r.GetFollowerAsync(10, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseFollower?)null);

        _repoMock.Setup(r => r.GetFollowersCountAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(10, result.CourseId);
        Assert.Equal("PRN211", result.CourseCode);
        Assert.Equal(100, result.UserId);
        Assert.True(result.IsFollowing);
        Assert.Equal(1, result.FollowersCount);
        Assert.Equal("You are now following this Course Node.", result.Message);

        _repoMock.Verify(r => r.AddFollowerAsync(It.Is<CourseFollower>(f => f.CourseId == 10 && f.UserId == 100 && f.UnfollowedAt == null), It.IsAny<CancellationToken>()), Times.Once);
        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task FollowCourse_Reactivate_WhenPreviouslyUnfollowed_Success()
    {
        // Arrange
        var handler = new FollowCourseCommandHandler(_repoMock.Object);
        var command = new FollowCourseCommand(CourseId: 10, UserId: 100);

        var course = new CourseNode { CourseNodeId = 10, CourseCode = "PRN211", IsActive = true };
        var existingFollower = new CourseFollower
        {
            CourseFollowerId = 1,
            CourseId = 10,
            UserId = 100,
            FollowedAt = DateTime.UtcNow.AddDays(-10),
            UnfollowedAt = DateTime.UtcNow.AddDays(-2)
        };

        _repoMock.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        _repoMock.Setup(r => r.GetFollowerAsync(10, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingFollower);

        _repoMock.Setup(r => r.GetFollowersCountAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(5);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.IsFollowing);
        Assert.Null(existingFollower.UnfollowedAt);
        Assert.Equal(5, result.FollowersCount);

        _repoMock.Verify(r => r.AddFollowerAsync(It.IsAny<CourseFollower>(), It.IsAny<CancellationToken>()), Times.Never);
        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task FollowCourse_AlreadyFollowing_Idempotent_Success()
    {
        // Arrange
        var handler = new FollowCourseCommandHandler(_repoMock.Object);
        var command = new FollowCourseCommand(CourseId: 10, UserId: 100);

        var course = new CourseNode { CourseNodeId = 10, CourseCode = "PRN211", IsActive = true };
        var existingFollower = new CourseFollower
        {
            CourseFollowerId = 1,
            CourseId = 10,
            UserId = 100,
            FollowedAt = DateTime.UtcNow.AddDays(-5),
            UnfollowedAt = null
        };

        _repoMock.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        _repoMock.Setup(r => r.GetFollowerAsync(10, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingFollower);

        _repoMock.Setup(r => r.GetFollowersCountAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(3);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.IsFollowing);
        Assert.Equal(3, result.FollowersCount);
        _repoMock.Verify(r => r.AddFollowerAsync(It.IsAny<CourseFollower>(), It.IsAny<CancellationToken>()), Times.Never);
        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task FollowCourse_CourseNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var handler = new FollowCourseCommandHandler(_repoMock.Object);
        var command = new FollowCourseCommand(CourseId: 999, UserId: 100);

        _repoMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseNode?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task FollowCourse_CourseInactive_ThrowsNotFoundException()
    {
        // Arrange
        var handler = new FollowCourseCommandHandler(_repoMock.Object);
        var command = new FollowCourseCommand(CourseId: 10, UserId: 100);

        var course = new CourseNode { CourseNodeId = 10, CourseCode = "PRN211", IsActive = false };
        _repoMock.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task FollowCourse_InvalidInputs_ThrowsValidationException()
    {
        var handler = new FollowCourseCommandHandler(_repoMock.Object);

        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(new FollowCourseCommand(0, 100), CancellationToken.None));
        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(new FollowCourseCommand(10, 0), CancellationToken.None));
    }

    [Fact]
    public async Task UnfollowCourse_CurrentlyFollowing_Success_ReturnsMsg29()
    {
        // Arrange
        var handler = new UnfollowCourseCommandHandler(_repoMock.Object);
        var command = new UnfollowCourseCommand(CourseId: 10, UserId: 100);

        var course = new CourseNode { CourseNodeId = 10, CourseCode = "PRN211", IsActive = true };
        var follower = new CourseFollower
        {
            CourseFollowerId = 1,
            CourseId = 10,
            UserId = 100,
            FollowedAt = DateTime.UtcNow.AddDays(-1),
            UnfollowedAt = null
        };

        _repoMock.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        _repoMock.Setup(r => r.GetFollowerAsync(10, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(follower);

        _repoMock.Setup(r => r.GetFollowersCountAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.False(result.IsFollowing);
        Assert.NotNull(follower.UnfollowedAt);
        Assert.Equal(0, result.FollowersCount);
        Assert.Equal("You have unfollowed this Course Node.", result.Message);

        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UnfollowCourse_NotFollowing_Idempotent_Success()
    {
        // Arrange
        var handler = new UnfollowCourseCommandHandler(_repoMock.Object);
        var command = new UnfollowCourseCommand(CourseId: 10, UserId: 100);

        var course = new CourseNode { CourseNodeId = 10, CourseCode = "PRN211", IsActive = true };

        _repoMock.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        _repoMock.Setup(r => r.GetFollowerAsync(10, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseFollower?)null);

        _repoMock.Setup(r => r.GetFollowersCountAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.False(result.IsFollowing);
        Assert.Equal(2, result.FollowersCount);
        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UnfollowCourse_CourseNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var handler = new UnfollowCourseCommandHandler(_repoMock.Object);
        var command = new UnfollowCourseCommand(CourseId: 999, UserId: 100);

        _repoMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseNode?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task UnfollowCourse_InvalidInputs_ThrowsValidationException()
    {
        var handler = new UnfollowCourseCommandHandler(_repoMock.Object);

        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(new UnfollowCourseCommand(0, 100), CancellationToken.None));
        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(new UnfollowCourseCommand(10, 0), CancellationToken.None));
    }
}
