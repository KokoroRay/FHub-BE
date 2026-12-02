using Content.Application.DTOs.CourseReviews;
using Content.Application.Interfaces;
using Content.Application.Validators.CourseReviews;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Commands.CourseReviews;

/*
 * LUỒNG DỮ LIỆU COURSE REVIEW COMMAND HANDLERS (TỪ TRÊN XUỐNG DƯỚI):
 * 1. Nhận Command (`Create/Update/DeleteCourseReviewCommand`) từ `CourseReviewsController` (sau khi qua FluentValidation).
 * 2. Kiểm tra rule nghiệp vụ (không trùng đánh giá cùng môn + học kỳ, kiểm tra quyền sở hữu/privileged khi sửa/xóa).
 * 3. Gọi `ICourseReviewRepository` (`CourseReviewRepository.cs`) để ghi/cập nhật/xóa mềm entity `CourseReview` vào PostgreSQL.
 * 4. Map entity sang `CourseReviewDto` và trả ngược về `CourseReviewsController`.
 */

// Xử lý các lệnh tạo, cập nhật và xóa mềm đánh giá môn học.
public sealed class CourseReviewCommandHandlers(
    ICourseReviewRepository repository,
    TimeProvider clock) :
    IRequestHandler<CreateCourseReviewCommand, CourseReviewDto>,
    IRequestHandler<UpdateCourseReviewCommand, CourseReviewDto>,
    IRequestHandler<DeleteCourseReviewCommand>
{
    private DateTime Now => DateTime.SpecifyKind(clock.GetUtcNow().UtcDateTime, DateTimeKind.Unspecified);

    // Tạo đánh giá môn học mới (mỗi người dùng chỉ được đánh giá 1 lần cho mỗi môn và học kỳ).
    public async Task<CourseReviewDto> Handle(CreateCourseReviewCommand request, CancellationToken ct)
    {
        // Chuẩn hóa mã học kỳ và kiểm tra trùng lặp đánh giá của tác giả
        var normalizedSemester = CourseReviewTextRules.NormalizeSingleLine(request.Request.SemesterCode).ToUpperInvariant();

        var exists = await repository.ExistsForAuthorAndCourseTermAsync(
            request.UserId,
            request.Request.CourseId,
            normalizedSemester,
            request.Request.AcademicYear,
            null,
            ct);

        if (exists)
        {
            throw new CourseReviewException("CONFLICT", "You have already submitted an evaluation for this course and semester.");
        }

        // Khởi tạo thực thể đánh giá, gắn thẻ ngữ nghĩa và lưu vào cơ sở dữ liệu
        var review = new CourseReview
        {
            AuthorUserId = request.UserId,
            CourseId = request.Request.CourseId,
            SemesterCode = normalizedSemester,
            AcademicYear = request.Request.AcademicYear,
            OverallRating = request.Request.OverallRating,
            DifficultyRating = request.Request.DifficultyRating,
            WorkloadRating = request.Request.WorkloadRating,
            WorkloadHoursPerWeek = request.Request.WorkloadHoursPerWeek,
            ReviewContent = string.IsNullOrWhiteSpace(request.Request.ReviewContent) ? null : request.Request.ReviewContent.Trim(),
            SurvivalTips = string.IsNullOrWhiteSpace(request.Request.SurvivalTips) ? null : request.Request.SurvivalTips.Trim(),
            IsAnonymous = request.Request.IsAnonymous,
            IsPinned = false,
            Status = "PUBLISHED",
            CreatedAt = Now,
            UpdatedAt = Now
        };

        ApplyTags(review, request.Request.SemanticTagIds, request.UserId);
        repository.Add(review);
        await repository.SaveAsync(review, ct);

        return Map(review, request.UserId);
    }

    // Cập nhật đánh giá môn học hiện có (chỉ tác giả hoặc nhân viên có quyền).
    public async Task<CourseReviewDto> Handle(UpdateCourseReviewCommand request, CancellationToken ct)
    {
        // Tìm đánh giá và kiểm tra quyền chỉnh sửa
        var review = await repository.FindAsync(request.CourseReviewId, ct);
        if (review is null || review.DeletedAt.HasValue)
        {
            throw new CourseReviewException("NOT_FOUND", "Course review not found.");
        }

        if (review.AuthorUserId != request.UserId && !request.IsPrivileged)
        {
            throw new CourseReviewException("FORBIDDEN", "Only the author or authorized staff can update this course review.");
        }

        // Cập nhật điểm đánh giá, nội dung, trạng thái ẩn danh và đồng bộ thẻ ngữ nghĩa
        review.OverallRating = request.Request.OverallRating;
        review.DifficultyRating = request.Request.DifficultyRating;
        review.WorkloadRating = request.Request.WorkloadRating;
        review.WorkloadHoursPerWeek = request.Request.WorkloadHoursPerWeek;
        review.ReviewContent = string.IsNullOrWhiteSpace(request.Request.ReviewContent) ? null : request.Request.ReviewContent.Trim();
        review.SurvivalTips = string.IsNullOrWhiteSpace(request.Request.SurvivalTips) ? null : request.Request.SurvivalTips.Trim();
        if (request.Request.IsAnonymous.HasValue)
        {
            review.IsAnonymous = request.Request.IsAnonymous.Value;
        }

        ApplyTags(review, request.Request.SemanticTagIds, request.UserId);
        review.UpdatedAt = Now;

        await repository.SaveAsync(review, ct);

        return Map(review, request.UserId, request.IsPrivileged);
    }

    // Xóa mềm đánh giá môn học (chỉ tác giả hoặc nhân viên có quyền).
    public async Task Handle(DeleteCourseReviewCommand request, CancellationToken ct)
    {
        var review = await repository.FindAsync(request.CourseReviewId, ct);
        if (review is null || review.DeletedAt.HasValue)
        {
            throw new CourseReviewException("NOT_FOUND", "Course review not found.");
        }

        if (review.AuthorUserId != request.UserId && !request.IsPrivileged)
        {
            throw new CourseReviewException("FORBIDDEN", "Only the author or authorized staff can delete this course review.");
        }

        review.DeletedAt = Now;
        review.UpdatedAt = Now;

        await repository.SaveAsync(review, ct);
    }

    // Đồng bộ danh sách thẻ ngữ nghĩa gắn với đánh giá môn học.
    private void ApplyTags(CourseReview review, long[]? tagIds, long userId)
    {
        var ids = tagIds ?? [];
        foreach (var tag in review.ContentTags.Where(t => !ids.Contains(t.SemanticTagId)).ToArray())
        {
            review.ContentTags.Remove(tag);
        }

        foreach (var id in ids.Where(id => review.ContentTags.All(t => t.SemanticTagId != id)))
        {
            review.ContentTags.Add(new ContentTag
            {
                SemanticTagId = id,
                AssignedByUserId = userId,
                AssignedAt = Now
            });
        }
    }

    private static CourseReviewDto Map(CourseReview r, long? currentUserId = null, bool isPrivileged = false)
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
