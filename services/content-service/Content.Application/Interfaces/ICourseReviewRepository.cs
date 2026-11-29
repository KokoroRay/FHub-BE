using Content.Application.DTOs.CourseReviews;
using Content.Application.Features.Queries.CourseReviews;
using Content.Domain.Entities;

namespace Content.Application.Interfaces;

// Giao diện kho lưu trữ đánh giá môn học.
public interface ICourseReviewRepository
{
    void Add(CourseReview review);
    Task<CourseReview?> FindAsync(long id, CancellationToken ct);
    Task<bool> ExistsForAuthorAndCourseTermAsync(long authorUserId, long courseId, string semesterCode, short academicYear, long? excludeId, CancellationToken ct);
    Task SaveAsync(CourseReview review, CancellationToken ct);
    Task<CourseReviewPage> ListAsync(GetCourseReviewsListQuery query, CancellationToken ct);
}
