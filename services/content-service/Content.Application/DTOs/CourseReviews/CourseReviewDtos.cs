namespace Content.Application.DTOs.CourseReviews;

// Payload tạo đánh giá môn học mới.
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

// Payload cập nhật đánh giá môn học hiện có.
public sealed record UpdateCourseReviewRequest(
    short OverallRating,
    short DifficultyRating,
    short WorkloadRating,
    decimal? WorkloadHoursPerWeek = null,
    string? ReviewContent = null,
    string? SurvivalTips = null,
    bool? IsAnonymous = null,
    long[]? SemanticTagIds = null);

// Thông tin chi tiết đầy đủ của một đánh giá môn học.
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

// Thông tin đánh giá môn học hiển thị trong danh sách.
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

// Kết quả phân trang danh sách đánh giá môn học.
public sealed record CourseReviewPage(
    IReadOnlyList<CourseReviewListItemDto> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);
