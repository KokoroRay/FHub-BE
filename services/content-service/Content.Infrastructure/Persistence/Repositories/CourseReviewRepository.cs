using Content.Application.DTOs.CourseReviews;
using Content.Application.Features.Queries.CourseReviews;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Content.Infrastructure.Persistence.Repositories;

/*
 * LUỒNG DỮ LIỆU COURSE REVIEW REPOSITORY (TỪ TRÊN XUỐNG DƯỚI):
 * 1. Nhận yêu cầu truy vấn/lưu trữ từ `CourseReviewCommandHandlers` và `CourseReviewQueryHandlers`.
 * 2. Thao tác trực tiếp với `ContentDbContext.CourseReviews` (PostgreSQL schema `"Content"`), lọc `DeletedAt == null` và join `ContentTags`.
 * 3. Trả kết quả entity / `CourseReviewPage` / boolean kiểm tra trùng lặp ngược về tầng Application Handler.
 */
public sealed class CourseReviewRepository(ContentDbContext db) : ICourseReviewRepository
{
    public Task<CourseReview?> FindAsync(long id, CancellationToken ct) => db.CourseReviews
        .Include(r => r.ContentTags)
        .SingleOrDefaultAsync(r => r.CourseReviewId == id && r.DeletedAt == null, ct);

    public void Add(CourseReview review) => db.CourseReviews.Add(review);

    public async Task<bool> ExistsForAuthorAndCourseTermAsync(
        long authorUserId,
        long courseId,
        string semesterCode,
        short academicYear,
        long? excludeId,
        CancellationToken ct)
    {
        // Mỗi người dùng chỉ được đánh giá mỗi môn học tối đa 1 lần (không phân biệt học kỳ)
        var query = db.CourseReviews.AsNoTracking()
            .Where(r => r.AuthorUserId == authorUserId
                     && r.CourseId == courseId
                     && r.DeletedAt == null);

        if (excludeId.HasValue)
        {
            query = query.Where(r => r.CourseReviewId != excludeId.Value);
        }

        return await query.AnyAsync(ct);
    }

    public async Task SaveAsync(CourseReview review, CancellationToken ct)
    {
        db.ChangeTracker.DetectChanges();
        if (db.Entry(review).State != EntityState.Added)
        {
            foreach (var entry in db.ChangeTracker.Entries<ContentTag>().ToArray())
            {
                if (entry.State != EntityState.Added
                    && entry.Property(t => t.CourseReviewId).OriginalValue == review.CourseReviewId
                    && !review.ContentTags.Contains(entry.Entity))
                {
                    entry.State = EntityState.Deleted;
                }
            }
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.SaveChangesAsync(ct);
        await db.Entry(review).ReloadAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task<CourseReviewPage> ListAsync(GetCourseReviewsListQuery request, CancellationToken ct)
    {
        var query = db.CourseReviews.AsNoTracking()
            .Include(r => r.ContentTags)
            .Where(r => r.DeletedAt == null);

        if (request.Mine && request.CurrentUserId.HasValue)
        {
            query = query.Where(r => r.AuthorUserId == request.CurrentUserId.Value);
        }
        else
        {
            query = query.Where(r => r.Status == "PUBLISHED");
        }

        if (request.CourseId.HasValue)
        {
            query = query.Where(r => r.CourseId == request.CourseId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.SemesterCode))
        {
            var normalizedSemester = request.SemesterCode.Trim().ToUpperInvariant();
            query = query.Where(r => r.SemesterCode == normalizedSemester);
        }

        if (request.AcademicYear.HasValue)
        {
            query = query.Where(r => r.AcademicYear == request.AcademicYear.Value);
        }

        if (request.MinRating.HasValue)
        {
            query = query.Where(r => r.OverallRating >= request.MinRating.Value);
        }

        if (request.MaxRating.HasValue)
        {
            query = query.Where(r => r.OverallRating <= request.MaxRating.Value);
        }

        if (request.SemanticTagId.HasValue)
        {
            query = query.Where(r => r.ContentTags.Any(t => t.SemanticTagId == request.SemanticTagId.Value));
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var sanitizedSearch = request.Search.Trim()
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");
            var pattern = $"%{sanitizedSearch}%";

            query = query.Where(r => (r.ReviewContent != null && EF.Functions.ILike(r.ReviewContent, pattern, "\\"))
                                  || (r.SurvivalTips != null && EF.Functions.ILike(r.SurvivalTips, pattern, "\\")));
        }

        var sortedQuery = (request.SortBy?.ToLowerInvariant()) switch
        {
            "createdat_asc" or "oldest" => query.OrderByDescending(r => r.IsPinned).ThenBy(r => r.CreatedAt).ThenBy(r => r.CourseReviewId),
            "rating_desc" => query.OrderByDescending(r => r.IsPinned).ThenByDescending(r => r.OverallRating).ThenByDescending(r => r.CreatedAt),
            "rating_asc" => query.OrderByDescending(r => r.IsPinned).ThenBy(r => r.OverallRating).ThenByDescending(r => r.CreatedAt),
            "difficulty_desc" => query.OrderByDescending(r => r.IsPinned).ThenByDescending(r => r.DifficultyRating).ThenByDescending(r => r.CreatedAt),
            "workload_desc" => query.OrderByDescending(r => r.IsPinned).ThenByDescending(r => r.WorkloadRating).ThenByDescending(r => r.CreatedAt),
            _ => query.OrderByDescending(r => r.IsPinned).ThenByDescending(r => r.CreatedAt).ThenByDescending(r => r.CourseReviewId)
        };

        var total = await sortedQuery.CountAsync(ct);
        var items = await sortedQuery
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(r => new CourseReviewListItemDto(
                r.CourseReviewId,
                (!r.IsAnonymous || request.IsPrivileged || (request.CurrentUserId.HasValue && request.CurrentUserId.Value == r.AuthorUserId)) ? r.AuthorUserId : null,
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
                r.ContentTags.Select(t => t.SemanticTagId).Order().ToArray()))
            .ToListAsync(ct);

        return new CourseReviewPage(items, total, request.PageNumber, request.PageSize);
    }
}
