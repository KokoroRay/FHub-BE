using FluentAssertions;
using Moq;
using Taxonomy.Application.DTOs.Courses;
using Taxonomy.Application.Features.Commands.Courses;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Xunit;

namespace Taxonomy.UnitTests.Application;

public class CourseCommandHandlersTests
{
    private readonly Mock<ICourseNodeRepository> _repositoryMock = new();

    #region CreateCourseCommandHandler Tests

    [Theory]
    [InlineData("", "Course Name")]
    [InlineData("   ", "Course Name")]
    public async Task CreateCourse_EmptyCode_ThrowsValidationException(string code, string name)
    {
        var handler = new CreateCourseCommandHandler(_repositoryMock.Object);
        var command = new CreateCourseCommand(code, name, "Desc", 3, 1);

        var act = () => handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*Mã môn học không được để trống*");
    }

    [Theory]
    [InlineData("PRN211", "")]
    [InlineData("PRN211", "   ")]
    public async Task CreateCourse_EmptyName_ThrowsValidationException(string code, string name)
    {
        var handler = new CreateCourseCommandHandler(_repositoryMock.Object);
        var command = new CreateCourseCommand(code, name, "Desc", 3, 1);

        var act = () => handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*Tên môn học không được để trống*");
    }

    [Theory]
    [InlineData("INVALID")]
    [InlineData("123ABC")]
    [InlineData("PRN211XX")]
    public async Task CreateCourse_InvalidCodePattern_ThrowsValidationException(string code)
    {
        var handler = new CreateCourseCommandHandler(_repositoryMock.Object);
        var command = new CreateCourseCommand(code, "Course Name", "Desc", 3, 1);

        var act = () => handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*Mã môn học không hợp lệ*");
    }

    [Fact]
    public async Task CreateCourse_CodeAlreadyExists_ThrowsConflictException()
    {
        _repositoryMock.Setup(r => r.ExistsByCourseCodeAsync("PRN211", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new CreateCourseCommandHandler(_repositoryMock.Object);
        var command = new CreateCourseCommand("PRN211", "C# .NET", "Desc", 3, 1);

        var act = () => handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*đã tồn tại*");
    }

    [Fact]
    public async Task CreateCourse_ValidCommand_ReturnsCourseDto()
    {
        _repositoryMock.Setup(r => r.ExistsByCourseCodeAsync("PRN211", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var savedNode = new CourseNode
        {
            CourseNodeId = 101,
            CourseCode = "PRN211",
            CourseName = "Cross-Platform .NET",
            Description = "Desc",
            CreditCount = 3,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _repositoryMock.Setup(r => r.AddAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(savedNode);

        var handler = new CreateCourseCommandHandler(_repositoryMock.Object);
        var command = new CreateCourseCommand("prn211", "Cross-Platform .NET", "Desc", 3, 1);

        var result = await handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        result.CourseId.Should().Be(101);
        result.CourseCode.Should().Be("PRN211");
        result.CourseName.Should().Be("Cross-Platform .NET");
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region UpdateCourseCommandHandler Tests

    [Fact]
    public async Task UpdateCourse_InvalidId_ThrowsValidationException()
    {
        var handler = new UpdateCourseCommandHandler(_repositoryMock.Object);
        var command = new UpdateCourseCommand(0, "PRN211", "Name", null, 3, true, 1);

        var act = () => handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*ID môn học không hợp lệ*");
    }

    [Fact]
    public async Task UpdateCourse_EmptyCode_ThrowsValidationException()
    {
        var handler = new UpdateCourseCommandHandler(_repositoryMock.Object);
        var command = new UpdateCourseCommand(1, "", "Name", null, 3, true, 1);

        var act = () => handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*Mã môn học không được để trống*");
    }

    [Fact]
    public async Task UpdateCourse_EmptyName_ThrowsValidationException()
    {
        var handler = new UpdateCourseCommandHandler(_repositoryMock.Object);
        var command = new UpdateCourseCommand(1, "PRN211", "", null, 3, true, 1);

        var act = () => handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*Tên môn học không được để trống*");
    }

    [Fact]
    public async Task UpdateCourse_InvalidCodeFormat_ThrowsValidationException()
    {
        var handler = new UpdateCourseCommandHandler(_repositoryMock.Object);
        var command = new UpdateCourseCommand(1, "INVALID", "Name", null, 3, true, 1);

        var act = () => handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*Mã môn học không hợp lệ*");
    }

    [Fact]
    public async Task UpdateCourse_CourseNotFound_ThrowsNotFoundException()
    {
        _repositoryMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseNode?)null);

        var handler = new UpdateCourseCommandHandler(_repositoryMock.Object);
        var command = new UpdateCourseCommand(999, "PRN211", "Name", null, 3, true, 1);

        var act = () => handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task UpdateCourse_NewCodeAlreadyExists_ThrowsConflictException()
    {
        var existing = new CourseNode { CourseNodeId = 1, CourseCode = "PRN211", CourseName = "Old Name" };
        _repositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _repositoryMock.Setup(r => r.ExistsByCourseCodeAsync("PRN231", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new UpdateCourseCommandHandler(_repositoryMock.Object);
        var command = new UpdateCourseCommand(1, "PRN231", "New Name", null, 3, true, 1);

        var act = () => handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*đã được sử dụng*");
    }

    [Fact]
    public async Task UpdateCourse_ValidUpdate_UpdatesAndReturnsDto()
    {
        var existing = new CourseNode { CourseNodeId = 1, CourseCode = "PRN211", CourseName = "Old Name", IsActive = true };
        _repositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var handler = new UpdateCourseCommandHandler(_repositoryMock.Object);
        var command = new UpdateCourseCommand(1, "PRN211", "New Name Updated", "New Desc", 4, true, 2);

        var result = await handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        result.CourseName.Should().Be("New Name Updated");
        result.CreditCount.Should().Be(4);
        _repositoryMock.Verify(r => r.UpdateAsync(existing, It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region DeleteCourseCommandHandler Tests

    [Fact]
    public async Task DeleteCourse_InvalidId_ThrowsValidationException()
    {
        var handler = new DeleteCourseCommandHandler(_repositoryMock.Object);
        var command = new DeleteCourseCommand(0, 1);

        var act = () => handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task DeleteCourse_NotFound_ThrowsNotFoundException()
    {
        _repositoryMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseNode?)null);

        var handler = new DeleteCourseCommandHandler(_repositoryMock.Object);
        var command = new DeleteCourseCommand(999, 1);

        var act = () => handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task DeleteCourse_AlreadyInactive_ReturnsIdempotentSuccess()
    {
        var course = new CourseNode { CourseNodeId = 1, CourseCode = "PRN211", IsActive = false };
        _repositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        var handler = new DeleteCourseCommandHandler(_repositoryMock.Object);
        var command = new DeleteCourseCommand(1, 1);

        var response = await handler.Handle(command, CancellationToken.None);

        response.Success.Should().BeTrue();
        response.Message.Should().Contain("trước đó");
        _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteCourse_ActiveCourse_DeactivatesSuccessfully()
    {
        var course = new CourseNode { CourseNodeId = 1, CourseCode = "PRN211", IsActive = true };
        _repositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        var handler = new DeleteCourseCommandHandler(_repositoryMock.Object);
        var command = new DeleteCourseCommand(1, 1);

        var response = await handler.Handle(command, CancellationToken.None);

        response.Success.Should().BeTrue();
        course.IsActive.Should().BeFalse();
        _repositoryMock.Verify(r => r.UpdateAsync(course, It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region FollowCourseCommandHandler Tests

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public async Task FollowCourse_InvalidIds_ThrowsValidationException(long courseId, long userId)
    {
        var handler = new FollowCourseCommandHandler(_repositoryMock.Object);
        var command = new FollowCourseCommand(courseId, userId);

        var act = () => handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task FollowCourse_CourseNotFoundOrInactive_ThrowsNotFoundException()
    {
        _repositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CourseNode { CourseNodeId = 1, IsActive = false });

        var handler = new FollowCourseCommandHandler(_repositoryMock.Object);
        var command = new FollowCourseCommand(1, 10);

        var act = () => handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task FollowCourse_NeverFollowed_AddsNewFollower()
    {
        var course = new CourseNode { CourseNodeId = 1, CourseCode = "PRN211", IsActive = true };
        _repositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
        _repositoryMock.Setup(r => r.GetFollowerAsync(1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseFollower?)null);
        _repositoryMock.Setup(r => r.GetFollowersCountAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(5);

        var handler = new FollowCourseCommandHandler(_repositoryMock.Object);
        var command = new FollowCourseCommand(1, 10);

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsFollowing.Should().BeTrue();
        result.FollowersCount.Should().Be(5);
        _repositoryMock.Verify(r => r.AddFollowerAsync(It.IsAny<CourseFollower>(), It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task FollowCourse_PreviouslyUnfollowed_ReactivatesFollower()
    {
        var course = new CourseNode { CourseNodeId = 1, CourseCode = "PRN211", IsActive = true };
        var follower = new CourseFollower { CourseId = 1, UserId = 10, UnfollowedAt = DateTime.UtcNow.AddDays(-1) };

        _repositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
        _repositoryMock.Setup(r => r.GetFollowerAsync(1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(follower);
        _repositoryMock.Setup(r => r.GetFollowersCountAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(6);

        var handler = new FollowCourseCommandHandler(_repositoryMock.Object);
        var command = new FollowCourseCommand(1, 10);

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsFollowing.Should().BeTrue();
        follower.UnfollowedAt.Should().BeNull();
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task FollowCourse_AlreadyFollowing_Idempotent()
    {
        var course = new CourseNode { CourseNodeId = 1, CourseCode = "PRN211", IsActive = true };
        var follower = new CourseFollower { CourseId = 1, UserId = 10, UnfollowedAt = null };

        _repositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
        _repositoryMock.Setup(r => r.GetFollowerAsync(1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(follower);
        _repositoryMock.Setup(r => r.GetFollowersCountAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(7);

        var handler = new FollowCourseCommandHandler(_repositoryMock.Object);
        var command = new FollowCourseCommand(1, 10);

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsFollowing.Should().BeTrue();
        _repositoryMock.Verify(r => r.AddFollowerAsync(It.IsAny<CourseFollower>(), It.IsAny<CancellationToken>()), Times.Never);
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    #endregion

    #region UnfollowCourseCommandHandler Tests

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public async Task UnfollowCourse_InvalidIds_ThrowsValidationException(long courseId, long userId)
    {
        var handler = new UnfollowCourseCommandHandler(_repositoryMock.Object);
        var command = new UnfollowCourseCommand(courseId, userId);

        var act = () => handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task UnfollowCourse_CourseNotFound_ThrowsNotFoundException()
    {
        _repositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseNode?)null);

        var handler = new UnfollowCourseCommandHandler(_repositoryMock.Object);
        var command = new UnfollowCourseCommand(1, 10);

        var act = () => handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task UnfollowCourse_CurrentlyFollowing_UnfollowsSuccessfully()
    {
        var course = new CourseNode { CourseNodeId = 1, CourseCode = "PRN211" };
        var follower = new CourseFollower { CourseId = 1, UserId = 10, UnfollowedAt = null };

        _repositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
        _repositoryMock.Setup(r => r.GetFollowerAsync(1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(follower);
        _repositoryMock.Setup(r => r.GetFollowersCountAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        var handler = new UnfollowCourseCommandHandler(_repositoryMock.Object);
        var command = new UnfollowCourseCommand(1, 10);

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsFollowing.Should().BeFalse();
        follower.UnfollowedAt.Should().NotBeNull();
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UnfollowCourse_AlreadyUnfollowedOrNeverFollowed_Idempotent()
    {
        var course = new CourseNode { CourseNodeId = 1, CourseCode = "PRN211" };

        _repositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
        _repositoryMock.Setup(r => r.GetFollowerAsync(1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseFollower?)null);
        _repositoryMock.Setup(r => r.GetFollowersCountAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        var handler = new UnfollowCourseCommandHandler(_repositoryMock.Object);
        var command = new UnfollowCourseCommand(1, 10);

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsFollowing.Should().BeFalse();
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    #endregion
}
