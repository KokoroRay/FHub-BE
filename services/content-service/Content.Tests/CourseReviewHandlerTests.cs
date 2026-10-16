using Content.Application.DTOs.CourseReviews;
using Content.Application.Features.Commands.CourseReviews;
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
}
