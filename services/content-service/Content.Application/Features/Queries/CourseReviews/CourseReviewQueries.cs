using Content.Application.DTOs.CourseReviews;
using MediatR;

namespace Content.Application.Features.Queries.CourseReviews;

// Truy vấn danh sách đánh giá môn học có phân trang, lọc và sắp xếp.
public sealed record GetCourseReviewsListQuery(
    long? CurrentUserId,
    long? CourseId = null,
    string? SemesterCode = null,
    short? AcademicYear = null,
    short? MinRating = null,
    short? MaxRating = null,
    long? SemanticTagId = null,
    bool Mine = false,
    string? Search = null,
    string? SortBy = null,
    int PageNumber = 1,
    int PageSize = 20,
    bool IsPrivileged = false) : IRequest<CourseReviewPage>;

// Truy vấn chi tiết một đánh giá môn học theo ID.
public sealed record GetCourseReviewDetailQuery(
    long? CurrentUserId,
    long CourseReviewId,
    bool IsPrivileged = false) : IRequest<CourseReviewDto>;
