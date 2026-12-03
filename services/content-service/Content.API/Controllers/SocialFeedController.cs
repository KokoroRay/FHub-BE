using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Content.Application.DTOs.Articles;
using Content.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Content.API.Controllers;

// Controller tổng hợp bảng tin mạng xã hội (Following, Trending, Profile Activity Timeline)
// Chỉ truy vấn read-only trên dữ liệu hiện có, không thay đổi DB entity/schema
[ApiController]
[Route("api/content/feed")]
public sealed class SocialFeedController(ContentDbContext db) : ControllerBase
{
    public sealed record FollowingFeedRequest(
        IReadOnlyList<long>? AuthorUserIds = null,
        IReadOnlyList<long>? CourseIds = null,
        int Page = 1,
        int PageSize = 20);

    public sealed record FeedPostDto(
        string Type,
        long NumericId,
        string Id,
        string Title,
        string Summary,
        DateTime CreatedAt,
        long? AuthorUserId,
        long? CourseId,
        string Status,
        bool IsAnonymous,
        bool IsPinned,
        int AnswerCount,
        int CommentCount,
        int ViewCount,
        string? CoverImageUrl,
        double HotScore);

    public sealed record TimelineActivityDto(
        string ActivityType,
        string TargetType,
        long TargetId,
        long? ParentQuestionId,
        string Title,
        string Preview,
        DateTime CreatedAt,
        long? CourseId,
        string Status);

    // Bảng tin Xu hướng (Trending / Hot) tính theo độ tương tác giảm dần theo thời gian (time-decay)
    [HttpGet("trending")]
    public async Task<IActionResult> GetTrending(
        [FromQuery] int limit = 20,
        [FromQuery] long? courseId = null,
        CancellationToken ct = default)
    {
        var take = Math.Clamp(limit, 1, 50);
        var cutoff = DateTime.UtcNow.AddDays(-30);
        var now = DateTime.UtcNow;

        var qQuery = db.Questions.AsNoTracking()
            .Where(q => q.DeletedAt == null && !q.IsAnonymous && (q.Status == "OPEN" || q.Status == "RESOLVED") && q.CreatedAt >= cutoff);
        if (courseId.HasValue) qQuery = qQuery.Where(q => q.CourseId == courseId.Value);

        var questions = await qQuery
            .OrderByDescending(q => q.CreatedAt)
            .Take(100)
            .Select(q => new
            {
                q.QuestionId,
                q.Title,
                q.Body,
                q.CreatedAt,
                q.AuthorUserId,
                q.CourseId,
                q.Status,
                q.IsPinned,
                q.ViewCount,
                AnswerCount = q.Answers.Count(a => a.DeletedAt == null),
                CommentCount = q.Comments.Count(c => c.DeletedAt == null)
            })
            .ToListAsync(ct);

        var articles = courseId.HasValue
            ? []
            : await db.Articles.AsNoTracking()
                .Where(a => a.DeletedAt == null && a.Status == "PUBLISHED" && a.CreatedAt >= cutoff)
                .OrderByDescending(a => a.CreatedAt)
                .Take(100)
                .Select(a => new
                {
                    a.ArticleId,
                    a.Title,
                    a.Summary,
                    a.Content,
                    a.CreatedAt,
                    a.AuthorUserId,
                    a.Status,
                    a.CoverImageUrl,
                    CommentCount = a.Comments.Count(c => c.DeletedAt == null)
                })
                .ToListAsync(ct);

        var wfQuery = db.Workflows.AsNoTracking()
            .Where(w => w.DeletedAt == null && w.Status == "PUBLISHED" && w.CreatedAt >= cutoff);
        if (courseId.HasValue) wfQuery = wfQuery.Where(w => w.CourseId == courseId.Value);

        var workflows = await wfQuery
            .OrderByDescending(w => w.CreatedAt)
            .Take(100)
            .Select(w => new
            {
                w.WorkflowId,
                w.Title,
                w.Summary,
                w.CreatedAt,
                w.AuthorUserId,
                w.CourseId,
                w.Status,
                w.IsPinned,
                CommentCount = w.Comments.Count(c => c.DeletedAt == null)
            })
            .ToListAsync(ct);

        var items = new List<FeedPostDto>(questions.Count + articles.Count + workflows.Count);

        foreach (var q in questions)
        {
            var engagement = q.AnswerCount * 3.0 + q.CommentCount * 1.5 + q.ViewCount * 0.1 + (q.IsPinned ? 5.0 : 0.0);
            var ageHours = Math.Max(0, (now - q.CreatedAt).TotalHours);
            var score = (engagement + 1.0) / Math.Pow(ageHours + 2.0, 1.5);
            items.Add(new FeedPostDto(
                "QUESTION", q.QuestionId, $"q-{q.QuestionId}", q.Title,
                Truncate(q.Body, 220), q.CreatedAt, q.AuthorUserId, q.CourseId,
                q.Status, false, q.IsPinned, q.AnswerCount, q.CommentCount, q.ViewCount, null, Math.Round(score, 4)));
        }

        foreach (var a in articles)
        {
            var engagement = a.CommentCount * 2.0 + 2.0;
            var ageHours = Math.Max(0, (now - a.CreatedAt).TotalHours);
            var score = (engagement + 1.0) / Math.Pow(ageHours + 2.0, 1.5);
            items.Add(new FeedPostDto(
                "ARTICLE", a.ArticleId, $"art-{a.ArticleId}", a.Title,
                Truncate(a.Summary ?? a.Content, 220), a.CreatedAt, a.AuthorUserId, null,
                a.Status, false, false, 0, a.CommentCount, 0, a.CoverImageUrl, Math.Round(score, 4)));
        }

        foreach (var w in workflows)
        {
            var engagement = w.CommentCount * 2.0 + 2.5 + (w.IsPinned ? 5.0 : 0.0);
            var ageHours = Math.Max(0, (now - w.CreatedAt).TotalHours);
            var score = (engagement + 1.0) / Math.Pow(ageHours + 2.0, 1.5);
            items.Add(new FeedPostDto(
                "WORKFLOW", w.WorkflowId, $"wf-{w.WorkflowId}", w.Title,
                Truncate(w.Summary ?? string.Empty, 220), w.CreatedAt, w.AuthorUserId, w.CourseId,
                w.Status, false, w.IsPinned, 0, w.CommentCount, 0, null, Math.Round(score, 4)));
        }

        var ranked = items.OrderByDescending(x => x.HotScore).ThenByDescending(x => x.CreatedAt).Take(take).ToList();
        return Ok(new ApiResponse<object>(true, "Trending feed retrieved successfully.", new { items = ranked, total = ranked.Count }));
    }

    // Bảng tin Đang theo dõi (Following Feed) lọc theo danh sách người dùng và môn học đang follow
    [HttpPost("following")]
    public async Task<IActionResult> GetFollowing([FromBody] FollowingFeedRequest request, CancellationToken ct = default)
    {
        var authorIds = (request.AuthorUserIds ?? []).Where(id => id > 0).Distinct().ToList();
        var courseIds = (request.CourseIds ?? []).Where(id => id > 0).Distinct().ToList();
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 50);

        if (authorIds.Count == 0 && courseIds.Count == 0)
        {
            return Ok(new ApiResponse<object>(true, "Following feed is empty.", new { items = Array.Empty<FeedPostDto>(), page, pageSize, total = 0 }));
        }

        var questions = await db.Questions.AsNoTracking()
            .Where(q => q.DeletedAt == null && !q.IsAnonymous && (q.Status == "OPEN" || q.Status == "RESOLVED")
                && (authorIds.Contains(q.AuthorUserId) || (q.CourseId.HasValue && courseIds.Contains(q.CourseId.Value))))
            .OrderByDescending(q => q.CreatedAt)
            .Take(page * pageSize)
            .Select(q => new FeedPostDto(
                "QUESTION", q.QuestionId, $"q-{q.QuestionId}", q.Title,
                q.Body.Length > 220 ? q.Body.Substring(0, 220) + "..." : q.Body,
                q.CreatedAt, q.AuthorUserId, q.CourseId, q.Status, false, q.IsPinned,
                q.Answers.Count(a => a.DeletedAt == null),
                q.Comments.Count(c => c.DeletedAt == null),
                q.ViewCount, null, 0))
            .ToListAsync(ct);

        var articles = authorIds.Count == 0
            ? []
            : await db.Articles.AsNoTracking()
                .Where(a => a.DeletedAt == null && a.Status == "PUBLISHED"
                    && a.AuthorUserId.HasValue && authorIds.Contains(a.AuthorUserId.Value))
                .OrderByDescending(a => a.CreatedAt)
                .Take(page * pageSize)
                .Select(a => new FeedPostDto(
                    "ARTICLE", a.ArticleId, $"art-{a.ArticleId}", a.Title,
                    (a.Summary ?? a.Content).Length > 220 ? (a.Summary ?? a.Content).Substring(0, 220) + "..." : (a.Summary ?? a.Content),
                    a.CreatedAt, a.AuthorUserId, null, a.Status, false, false,
                    0, a.Comments.Count(c => c.DeletedAt == null), 0, a.CoverImageUrl, 0))
                .ToListAsync(ct);

        var workflows = await db.Workflows.AsNoTracking()
            .Where(w => w.DeletedAt == null && w.Status == "PUBLISHED"
                && (authorIds.Contains(w.AuthorUserId) || (w.CourseId.HasValue && courseIds.Contains(w.CourseId.Value))))
            .OrderByDescending(w => w.CreatedAt)
            .Take(page * pageSize)
            .Select(w => new FeedPostDto(
                "WORKFLOW", w.WorkflowId, $"wf-{w.WorkflowId}", w.Title,
                (w.Summary ?? string.Empty).Length > 220 ? w.Summary!.Substring(0, 220) + "..." : (w.Summary ?? string.Empty),
                w.CreatedAt, w.AuthorUserId, w.CourseId, w.Status, false, w.IsPinned,
                0, w.Comments.Count(c => c.DeletedAt == null), 0, null, 0))
            .ToListAsync(ct);

        var merged = questions.Concat(articles).Concat(workflows)
            .OrderByDescending(x => x.CreatedAt)
            .ToList();

        var paged = merged.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Ok(new ApiResponse<object>(true, "Following feed retrieved successfully.", new { items = paged, page, pageSize, total = merged.Count }));
    }

    // Dòng thời gian hoạt động công khai của một người dùng trên trang cá nhân (Profile Timeline)
    [HttpGet("timeline/{userId:long}")]
    public async Task<IActionResult> GetUserTimeline(
        long userId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (userId <= 0)
        {
            return BadRequest(new ApiResponse<object>(false, "Invalid userId.", null));
        }

        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 50);
        var fetchLimit = safePage * safeSize;

        var questions = await db.Questions.AsNoTracking()
            .Where(q => q.DeletedAt == null && !q.IsAnonymous && q.AuthorUserId == userId)
            .OrderByDescending(q => q.CreatedAt)
            .Take(fetchLimit)
            .Select(q => new TimelineActivityDto(
                "ASKED_QUESTION", "QUESTION", q.QuestionId, q.QuestionId,
                q.Title, q.Body.Length > 180 ? q.Body.Substring(0, 180) + "..." : q.Body,
                q.CreatedAt, q.CourseId, q.Status))
            .ToListAsync(ct);

        var answers = await db.Answers.AsNoTracking()
            .Where(a => a.DeletedAt == null && !a.IsAnonymous && a.AuthorUserId == userId)
            .OrderByDescending(a => a.CreatedAt)
            .Take(fetchLimit)
            .Select(a => new TimelineActivityDto(
                "ANSWERED_QUESTION", "QUESTION", a.QuestionId, a.QuestionId,
                a.Question != null ? a.Question.Title : $"Câu hỏi #{a.QuestionId}",
                a.Body.Length > 180 ? a.Body.Substring(0, 180) + "..." : a.Body,
                a.CreatedAt, a.Question != null ? a.Question.CourseId : null, a.Status))
            .ToListAsync(ct);

        var articles = await db.Articles.AsNoTracking()
            .Where(a => a.DeletedAt == null && a.Status == "PUBLISHED" && a.AuthorUserId == userId)
            .OrderByDescending(a => a.CreatedAt)
            .Take(fetchLimit)
            .Select(a => new TimelineActivityDto(
                "PUBLISHED_ARTICLE", "ARTICLE", a.ArticleId, null,
                a.Title, (a.Summary ?? a.Content).Length > 180 ? (a.Summary ?? a.Content).Substring(0, 180) + "..." : (a.Summary ?? a.Content),
                a.CreatedAt, null, a.Status))
            .ToListAsync(ct);

        var workflows = await db.Workflows.AsNoTracking()
            .Where(w => w.DeletedAt == null && w.Status == "PUBLISHED" && w.AuthorUserId == userId)
            .OrderByDescending(w => w.CreatedAt)
            .Take(fetchLimit)
            .Select(w => new TimelineActivityDto(
                "PUBLISHED_WORKFLOW", "WORKFLOW", w.WorkflowId, null,
                w.Title, (w.Summary ?? string.Empty).Length > 180 ? w.Summary!.Substring(0, 180) + "..." : (w.Summary ?? string.Empty),
                w.CreatedAt, w.CourseId, w.Status))
            .ToListAsync(ct);

        var timeline = questions.Concat(answers).Concat(articles).Concat(workflows)
            .OrderByDescending(x => x.CreatedAt)
            .ToList();

        var paged = timeline.Skip((safePage - 1) * safeSize).Take(safeSize).ToList();
        return Ok(new ApiResponse<object>(true, "User timeline retrieved successfully.", new { items = paged, page = safePage, pageSize = safeSize, total = timeline.Count }));
    }

    private static string Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength] + "...";
    }
}
