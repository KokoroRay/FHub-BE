using Content.Application.DTOs.CourseReviews;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Queries.CourseReviews;

/*
 * LUỒNG DỮ LIỆU COURSE REVIEW QUERY HANDLERS (TỪ TRÊN XUỐNG DƯỚI):
 * 1. Nhận Query (`GetCourseReviewsListQuery` / `GetCourseReviewDetailQuery`) từ `CourseReviewsController`.
 * 2. Kiểm tra điều kiện (vd: xem `mine=true` bắt buộc đăng nhập) -> gọi `ICourseReviewRepository` (`CourseReviewRepository.cs`) đọc từ PostgreSQL.
 * 3. Map sang `CourseReviewPage` / `CourseReviewDto` (ẩn `AuthorUserId` nếu `IsAnonymous` và người xem không phải tác giả/admin) rồi trả về Controller.
 */
// Xử lý các truy vấn đọc dữ liệu cho đánh giá môn học (Course Review).
public sealed class CourseReviewQueryHandlers(
    ICourseReviewRepository repository) :
    IRequestHandler<GetCourseReviewsListQuery, CourseReviewPage>,
    IRequestHandler<GetCourseReviewDetailQuery, CourseReviewDto>
{
    // Lấy danh sách đánh giá môn học có phân trang; yêu cầu đăng nhập nếu lọc theo bài của tôi
    public async Task<CourseReviewPage> Handle(GetCourseReviewsListQuery request, CancellationToken ct)
    {
        if (request.Mine && !request.CurrentUserId.HasValue)
        {
            throw new CourseReviewException("UNAUTHORIZED", "Authentication is required to view your own reviews.");
        }

        return await repository.ListAsync(request, ct);
    }

    // Lấy chi tiết một đánh giá môn học chưa bị xóa mềm
    public async Task<CourseReviewDto> Handle(GetCourseReviewDetailQuery request, CancellationToken ct)
    {
        var review = await repository.FindAsync(request.CourseReviewId, ct);
        if (review is null || review.DeletedAt.HasValue)
        {
            throw new CourseReviewException("NOT_FOUND", "Course review not found.");
        }

        return Map(review, request.CurrentUserId, request.IsPrivileged);
    }

    // Chuyển đổi entity CourseReview sang DTO và ẩn AuthorUserId nếu đánh giá ẩn danh
    private static CourseReviewDto Map(CourseReview r, long? currentUserId, bool isPrivileged)
    {
        var isAuthor = currentUserId.HasValue && currentUserId.Value == r.AuthorUserId;
        var showAuthor = !r.IsAnonymous || isAuthor || isPrivileged;

        return new CourseReviewDto(
            r.CourseReviewId,
            showAuthor ? r.AuthorUserId : null,
            r.CourseId,
            r.SemesterCode,
            r.AcademicYear,
            r.OverallRating,
            r.DifficultyRating,
            r.WorkloadRating,
            r.WorkloadHoursPerWeek,
            r.ReviewContent,
            r.SurvivalTips,
            r.IsAnonymous,
            r.IsPinned,
            r.Status,
            r.CreatedAt,
            r.UpdatedAt,
            r.ContentTags.Select(t => t.SemanticTagId).Order().ToArray());
    }
}
