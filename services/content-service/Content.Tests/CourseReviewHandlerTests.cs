using Content.Application.DTOs.CourseReviews;
using Content.Application.Features.Commands.CourseReviews;
using Content.Application.Features.Queries.CourseReviews;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using Moq;
using Xunit;

namespace Content.Tests;

public sealed class CourseReviewHandlerTests
{
    private readonly Mock<ICourseReviewRepository> _repository = new();

    private CourseReviewCommandHandlers CommandHandlers =>
        new(_repository.Object, TimeProvider.System);

    [Fact]
    public async Task Create_CourseReview_Success_Saves_And_Returns_Dto()
    {
        // Arrange
        var userId = 42L;
        var request = new CreateCourseReviewRequest(
            CourseId: 200L,
            SemesterCode: "faLL2026",
            AcademicYear: 2026,
            OverallRating: 5,
            DifficultyRating: 4,
            WorkloadRating: 3,
            WorkloadHoursPerWeek: 15.0m,
            ReviewContent: "Mon hoc rat huu ich va chat luong.",
            SurvivalTips: "On ky cac de thi cac nam truoc.",
            IsAnonymous: false,
            SemanticTagIds: [1, 2]);

        _repository
            .Setup(r => r.ExistsForAuthorAndCourseTermAsync(userId, 200L, "FALL2026", 2026, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _repository
            .Setup(r => r.SaveAsync(It.IsAny<CourseReview>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var command = new CreateCourseReviewCommand(userId, request);

        // Act
        var result = await CommandHandlers.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(userId, result.AuthorUserId);
        Assert.Equal(200L, result.CourseId);
        Assert.Equal("FALL2026", result.SemesterCode);
        Assert.Equal((short)2026, result.AcademicYear);
        Assert.Equal((short)5, result.OverallRating);
        Assert.Equal((short)4, result.DifficultyRating);
        Assert.Equal((short)3, result.WorkloadRating);
        Assert.Equal(15.0m, result.WorkloadHoursPerWeek);
        Assert.Equal("Mon hoc rat huu ich va chat luong.", result.ReviewContent);
        Assert.Equal("On ky cac de thi cac nam truoc.", result.SurvivalTips);
        Assert.False(result.IsAnonymous);
        Assert.Equal("PUBLISHED", result.Status);
        Assert.Equal([1, 2], result.SemanticTagIds);

        _repository.Verify(r => r.Add(It.Is<CourseReview>(cr =>
            cr.AuthorUserId == userId &&
            cr.CourseId == 200L &&
            cr.SemesterCode == "FALL2026" &&
            cr.AcademicYear == 2026 &&
            cr.Status == "PUBLISHED" &&
            cr.ContentTags.Count == 2)), Times.Once);

        _repository.Verify(r => r.SaveAsync(It.IsAny<CourseReview>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_CourseReview_Duplicate_Throws_Conflict_Exception()
    {
        // Arrange
        var userId = 42L;
        var request = new CreateCourseReviewRequest(
            CourseId: 200L,
            SemesterCode: "FALL2026",
            AcademicYear: 2026,
            OverallRating: 5,
            DifficultyRating: 4,
            WorkloadRating: 3);

        _repository
            .Setup(r => r.ExistsForAuthorAndCourseTermAsync(userId, 200L, "FALL2026", 2026, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new CreateCourseReviewCommand(userId, request);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<CourseReviewException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("CONFLICT", ex.Code);
        Assert.Contains("already submitted", ex.Message);

        _repository.Verify(r => r.Add(It.IsAny<CourseReview>()), Times.Never);
        _repository.Verify(r => r.SaveAsync(It.IsAny<CourseReview>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_CourseReview_Anonymous_Returns_Author_To_Creator()
    {
        // Arrange
        var userId = 99L;
        var request = new CreateCourseReviewRequest(
            CourseId: 300L,
            SemesterCode: "SUMMER2026",
            AcademicYear: 2026,
            OverallRating: 4,
            DifficultyRating: 3,
            WorkloadRating: 2,
            IsAnonymous: true);

        _repository
            .Setup(r => r.ExistsForAuthorAndCourseTermAsync(userId, 300L, "SUMMER2026", 2026, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _repository
            .Setup(r => r.SaveAsync(It.IsAny<CourseReview>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var command = new CreateCourseReviewCommand(userId, request);

        // Act
        var result = await CommandHandlers.Handle(command, CancellationToken.None);

        // Assert: Creator sees their own AuthorUserId even though IsAnonymous is true
        Assert.True(result.IsAnonymous);
        Assert.Equal(userId, result.AuthorUserId);
    }

    private CourseReviewQueryHandlers QueryHandlers =>
        new(_repository.Object);

    [Fact]
    public async Task GetDetail_Success_Returns_CourseReviewDto()
    {
        // Arrange
        var review = new CourseReview
        {
            CourseReviewId = 55L,
            AuthorUserId = 10L,
            CourseId = 100L,
            SemesterCode = "FALL2026",
            AcademicYear = 2026,
            OverallRating = 5,
            DifficultyRating = 3,
            WorkloadRating = 4,
            WorkloadHoursPerWeek = 10.0m,
            ReviewContent = "Great subject",
            SurvivalTips = "Follow instructions",
            IsAnonymous = false,
            Status = "PUBLISHED",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _repository
            .Setup(r => r.FindAsync(55L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(review);

        var query = new GetCourseReviewDetailQuery(CurrentUserId: 20L, CourseReviewId: 55L);

        // Act
        var result = await QueryHandlers.Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(55L, result.CourseReviewId);
        Assert.Equal(10L, result.AuthorUserId);
        Assert.Equal(5, result.OverallRating);
    }

    [Fact]
    public async Task GetDetail_NotFound_Throws_NotFound_Exception()
    {
        // Arrange
        _repository
            .Setup(r => r.FindAsync(999L, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseReview?)null);

        var query = new GetCourseReviewDetailQuery(CurrentUserId: 1L, CourseReviewId: 999L);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<CourseReviewException>(() =>
            QueryHandlers.Handle(query, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task GetDetail_SoftDeleted_Throws_NotFound_Exception()
    {
        // Arrange
        var review = new CourseReview
        {
            CourseReviewId = 55L,
            AuthorUserId = 10L,
            CourseId = 100L,
            DeletedAt = DateTime.UtcNow
        };

        _repository
            .Setup(r => r.FindAsync(55L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(review);

        var query = new GetCourseReviewDetailQuery(CurrentUserId: 1L, CourseReviewId: 55L);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<CourseReviewException>(() =>
            QueryHandlers.Handle(query, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task GetDetail_Anonymous_Masks_Author_For_Other_Users()
    {
        // Arrange
        var review = new CourseReview
        {
            CourseReviewId = 55L,
            AuthorUserId = 10L,
            CourseId = 100L,
            IsAnonymous = true,
            Status = "PUBLISHED"
        };

        _repository
            .Setup(r => r.FindAsync(55L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(review);

        var query = new GetCourseReviewDetailQuery(CurrentUserId: 99L, CourseReviewId: 55L, IsPrivileged: false);

        // Act
        var result = await QueryHandlers.Handle(query, CancellationToken.None);

        // Assert: Author is hidden
        Assert.True(result.IsAnonymous);
        Assert.Null(result.AuthorUserId);
    }

    [Fact]
    public async Task GetDetail_Anonymous_Shows_Author_To_Author_Themselves()
    {
        // Arrange
        var review = new CourseReview
        {
            CourseReviewId = 55L,
            AuthorUserId = 10L,
            CourseId = 100L,
            IsAnonymous = true,
            Status = "PUBLISHED"
        };

        _repository
            .Setup(r => r.FindAsync(55L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(review);

        var query = new GetCourseReviewDetailQuery(CurrentUserId: 10L, CourseReviewId: 55L, IsPrivileged: false);

        // Act
        var result = await QueryHandlers.Handle(query, CancellationToken.None);

        // Assert: Author sees their own ID
        Assert.True(result.IsAnonymous);
        Assert.Equal(10L, result.AuthorUserId);
    }

    [Fact]
    public async Task GetDetail_Anonymous_Shows_Author_To_Privileged_Staff()
    {
        // Arrange
        var review = new CourseReview
        {
            CourseReviewId = 55L,
            AuthorUserId = 10L,
            CourseId = 100L,
            IsAnonymous = true,
            Status = "PUBLISHED"
        };

        _repository
            .Setup(r => r.FindAsync(55L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(review);

        var query = new GetCourseReviewDetailQuery(CurrentUserId: 999L, CourseReviewId: 55L, IsPrivileged: true);

        // Act
        var result = await QueryHandlers.Handle(query, CancellationToken.None);

        // Assert: Privileged staff can see author ID
        Assert.True(result.IsAnonymous);
        Assert.Equal(10L, result.AuthorUserId);
    }

    [Fact]
    public async Task GetList_Calls_Repository_And_Returns_Page()
    {
        // Arrange
        var page = new CourseReviewPage([], 0, 1, 20);
        var query = new GetCourseReviewsListQuery(CurrentUserId: 1L, CourseId: 100L);

        _repository
            .Setup(r => r.ListAsync(query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(page);

        // Act
        var result = await QueryHandlers.Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(0, result.TotalCount);
        _repository.Verify(r => r.ListAsync(query, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetList_Mine_Without_CurrentUserId_Throws_Unauthorized()
    {
        // Arrange
        var query = new GetCourseReviewsListQuery(CurrentUserId: null, Mine: true);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<CourseReviewException>(() =>
            QueryHandlers.Handle(query, CancellationToken.None));

        Assert.Equal("UNAUTHORIZED", ex.Code);
    }

    [Fact]
    public async Task Update_CourseReview_Success_When_Author()
    {
        // Arrange
        var review = new CourseReview
        {
            CourseReviewId = 70L,
            AuthorUserId = 10L,
            CourseId = 100L,
            SemesterCode = "FALL2026",
            AcademicYear = 2026,
            OverallRating = 3,
            DifficultyRating = 3,
            WorkloadRating = 3,
            Status = "PUBLISHED",
            CreatedAt = DateTime.UtcNow.AddDays(-2),
            UpdatedAt = DateTime.UtcNow.AddDays(-2)
        };

        _repository
            .Setup(r => r.FindAsync(70L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(review);

        _repository
            .Setup(r => r.SaveAsync(It.IsAny<CourseReview>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var updateReq = new UpdateCourseReviewRequest(
            OverallRating: 5,
            DifficultyRating: 4,
            WorkloadRating: 4,
            WorkloadHoursPerWeek: 16.0m,
            ReviewContent: "Updated review content",
            SurvivalTips: "Updated tips",
            IsAnonymous: true,
            SemanticTagIds: [2, 3]);

        var command = new UpdateCourseReviewCommand(UserId: 10L, CourseReviewId: 70L, Request: updateReq, IsPrivileged: false);

        // Act
        var result = await CommandHandlers.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(5, result.OverallRating);
        Assert.Equal(4, result.DifficultyRating);
        Assert.Equal(4, result.WorkloadRating);
        Assert.Equal(16.0m, result.WorkloadHoursPerWeek);
        Assert.Equal("Updated review content", result.ReviewContent);
        Assert.Equal("Updated tips", result.SurvivalTips);
        Assert.True(result.IsAnonymous);
        Assert.Equal([2, 3], result.SemanticTagIds);

        _repository.Verify(r => r.SaveAsync(review, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Update_CourseReview_Success_When_Privileged_Staff()
    {
        // Arrange
        var review = new CourseReview
        {
            CourseReviewId = 70L,
            AuthorUserId = 10L,
            CourseId = 100L,
            OverallRating = 3,
            DifficultyRating = 3,
            WorkloadRating = 3,
            Status = "PUBLISHED"
        };

        _repository
            .Setup(r => r.FindAsync(70L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(review);

        _repository
            .Setup(r => r.SaveAsync(It.IsAny<CourseReview>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var updateReq = new UpdateCourseReviewRequest(5, 4, 3);
        var command = new UpdateCourseReviewCommand(UserId: 999L, CourseReviewId: 70L, Request: updateReq, IsPrivileged: true);

        // Act
        var result = await CommandHandlers.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(5, result.OverallRating);
        _repository.Verify(r => r.SaveAsync(review, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Update_CourseReview_Throws_Forbidden_When_Not_Author()
    {
        // Arrange
        var review = new CourseReview
        {
            CourseReviewId = 70L,
            AuthorUserId = 10L,
            CourseId = 100L
        };

        _repository
            .Setup(r => r.FindAsync(70L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(review);

        var updateReq = new UpdateCourseReviewRequest(5, 4, 3);
        var command = new UpdateCourseReviewCommand(UserId: 20L, CourseReviewId: 70L, Request: updateReq, IsPrivileged: false);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<CourseReviewException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("FORBIDDEN", ex.Code);
        _repository.Verify(r => r.SaveAsync(It.IsAny<CourseReview>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Update_CourseReview_Throws_NotFound_When_Not_Exists()
    {
        // Arrange
        _repository
            .Setup(r => r.FindAsync(999L, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseReview?)null);

        var updateReq = new UpdateCourseReviewRequest(5, 4, 3);
        var command = new UpdateCourseReviewCommand(UserId: 10L, CourseReviewId: 999L, Request: updateReq, IsPrivileged: false);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<CourseReviewException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task Update_CourseReview_Throws_NotFound_When_SoftDeleted()
    {
        // Arrange
        var review = new CourseReview
        {
            CourseReviewId = 70L,
            AuthorUserId = 10L,
            CourseId = 100L,
            DeletedAt = DateTime.UtcNow
        };

        _repository
            .Setup(r => r.FindAsync(70L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(review);

        var updateReq = new UpdateCourseReviewRequest(5, 4, 3);
        var command = new UpdateCourseReviewCommand(UserId: 10L, CourseReviewId: 70L, Request: updateReq, IsPrivileged: false);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<CourseReviewException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task Delete_CourseReview_Success_When_Author()
    {
        // Arrange
        var review = new CourseReview
        {
            CourseReviewId = 70L,
            AuthorUserId = 10L,
            CourseId = 100L,
            Status = "PUBLISHED",
            CreatedAt = DateTime.UtcNow.AddDays(-2),
            UpdatedAt = DateTime.UtcNow.AddDays(-2)
        };

        _repository
            .Setup(r => r.FindAsync(70L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(review);

        _repository
            .Setup(r => r.SaveAsync(It.IsAny<CourseReview>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var command = new DeleteCourseReviewCommand(UserId: 10L, CourseReviewId: 70L, IsPrivileged: false);

        // Act
        await CommandHandlers.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(review.DeletedAt);
        _repository.Verify(r => r.SaveAsync(review, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Delete_CourseReview_Success_When_Privileged_Staff()
    {
        // Arrange
        var review = new CourseReview
        {
            CourseReviewId = 70L,
            AuthorUserId = 10L,
            CourseId = 100L,
            Status = "PUBLISHED"
        };

        _repository
            .Setup(r => r.FindAsync(70L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(review);

        _repository
            .Setup(r => r.SaveAsync(It.IsAny<CourseReview>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var command = new DeleteCourseReviewCommand(UserId: 999L, CourseReviewId: 70L, IsPrivileged: true);

        // Act
        await CommandHandlers.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(review.DeletedAt);
        _repository.Verify(r => r.SaveAsync(review, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Delete_CourseReview_Throws_Forbidden_When_Not_Author()
    {
        // Arrange
        var review = new CourseReview
        {
            CourseReviewId = 70L,
            AuthorUserId = 10L,
            CourseId = 100L
        };

        _repository
            .Setup(r => r.FindAsync(70L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(review);

        var command = new DeleteCourseReviewCommand(UserId: 20L, CourseReviewId: 70L, IsPrivileged: false);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<CourseReviewException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("FORBIDDEN", ex.Code);
        _repository.Verify(r => r.SaveAsync(It.IsAny<CourseReview>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Delete_CourseReview_Throws_NotFound_When_Not_Exists()
    {
        // Arrange
        _repository
            .Setup(r => r.FindAsync(999L, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseReview?)null);

        var command = new DeleteCourseReviewCommand(UserId: 10L, CourseReviewId: 999L, IsPrivileged: false);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<CourseReviewException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task Delete_CourseReview_Throws_NotFound_When_Already_Deleted()
    {
        // Arrange
        var review = new CourseReview
        {
            CourseReviewId = 70L,
            AuthorUserId = 10L,
            CourseId = 100L,
            DeletedAt = DateTime.UtcNow
        };

        _repository
            .Setup(r => r.FindAsync(70L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(review);

        var command = new DeleteCourseReviewCommand(UserId: 10L, CourseReviewId: 70L, IsPrivileged: false);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<CourseReviewException>(() =>
            CommandHandlers.Handle(command, CancellationToken.None));

        Assert.Equal("NOT_FOUND", ex.Code);
    }
}
