using Content.Application.DTOs.CourseReviews;
using MediatR;

namespace Content.Application.Features.Commands.CourseReviews;

// Lệnh tạo đánh giá môn học mới.
public sealed record CreateCourseReviewCommand(
    long UserId,
    CreateCourseReviewRequest Request) : IRequest<CourseReviewDto>;

// Lệnh cập nhật đánh giá môn học (hỗ trợ quyền quản trị viên/điều phối viên).
public sealed record UpdateCourseReviewCommand(
    long UserId,
    long CourseReviewId,
    UpdateCourseReviewRequest Request,
    bool IsPrivileged = false) : IRequest<CourseReviewDto>;

// Lệnh xóa mềm đánh giá môn học (hỗ trợ quyền quản trị viên/điều phối viên).
public sealed record DeleteCourseReviewCommand(
    long UserId,
    long CourseReviewId,
    bool IsPrivileged = false) : IRequest;
