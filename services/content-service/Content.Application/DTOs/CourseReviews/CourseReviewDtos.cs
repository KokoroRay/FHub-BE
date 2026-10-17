namespace Content.Application.DTOs.CourseReviews;

public sealed record CreateCourseReviewRequest(
    long CourseId,
    string SemesterCode,
    short AcademicYear,
    short OverallRating,
    short DifficultyRating,
    short WorkloadRating,
    decimal? WorkloadHoursPerWeek = null,
    string? ReviewContent = null,
    string? SurvivalTips = null,
    bool IsAnonymous = false,
    long[]? SemanticTagIds = null);

public sealed record UpdateCourseReviewRequest(
    short OverallRating,
    short DifficultyRating,
    short WorkloadRating,
    decimal? WorkloadHoursPerWeek = null,
    string? ReviewContent = null,
    string? SurvivalTips = null,
    bool? IsAnonymous = null,
    long[]? SemanticTagIds = null);

public sealed record CourseReviewDto(
    long CourseReviewId,
    long? AuthorUserId,
    long CourseId,
    string SemesterCode,
    short AcademicYear,
    short OverallRating,
    short DifficultyRating,
    short WorkloadRating,
    decimal? WorkloadHoursPerWeek,
    string? ReviewContent,
    string? SurvivalTips,
    bool IsAnonymous,
    bool IsPinned,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    long[] SemanticTagIds);

public sealed record CourseReviewListItemDto(
    long CourseReviewId,
    long? AuthorUserId,
    long CourseId,
    string SemesterCode,
    short AcademicYear,
    short OverallRating,
    short DifficultyRating,
    short WorkloadRating,
    decimal? WorkloadHoursPerWeek,
    string? ReviewContent,
    string? SurvivalTips,
    bool IsAnonymous,
    bool IsPinned,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    long[] SemanticTagIds);

public sealed record CourseReviewPage(
    IReadOnlyList<CourseReviewListItemDto> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);
