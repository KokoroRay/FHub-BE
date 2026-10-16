using Content.Application.DTOs.CourseReviews;
using MediatR;

namespace Content.Application.Features.Queries.CourseReviews;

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
    int PageSize = 20) : IRequest<CourseReviewPage>;

public sealed record GetCourseReviewDetailQuery(
    long? CurrentUserId,
    long CourseReviewId,
    bool IsPrivileged = false) : IRequest<CourseReviewDto>;
