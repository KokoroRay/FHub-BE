using Content.Application.DTOs.CourseReviews;
using MediatR;

namespace Content.Application.Features.Commands.CourseReviews;

public sealed record CreateCourseReviewCommand(
    long UserId,
    CreateCourseReviewRequest Request) : IRequest<CourseReviewDto>;

public sealed record UpdateCourseReviewCommand(
    long UserId,
    long CourseReviewId,
    UpdateCourseReviewRequest Request,
    bool IsPrivileged = false) : IRequest<CourseReviewDto>;

public sealed record DeleteCourseReviewCommand(
    long UserId,
    long CourseReviewId,
    bool IsPrivileged = false) : IRequest;
