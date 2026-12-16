using Content.Application.DTOs.Questions;
using Content.Application.Features.Queries.Questions;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Content.Infrastructure.Persistence.Repositories;

public sealed class QuestionRepository(ContentDbContext db) : IQuestionRepository
{
    private const string AnonymousAuthorName = "Sinh viên ẩn danh";

    public void AddQuestion(Question question) => db.Questions.Add(question);

    public Task<Question?> FindQuestionAsync(long id, CancellationToken ct) => db.Questions
        .Include(q => q.ContentTags)
        .Include(q => q.BestAnswer)
        .SingleOrDefaultAsync(q => q.QuestionId == id && q.DeletedAt == null, ct);

    public Task<Question?> FindQuestionWithDetailsAsync(long id, CancellationToken ct) => db.Questions
        .Include(q => q.ContentTags)
        .Include(q => q.BestAnswer)
        .Include(q => q.Answers.Where(a => a.DeletedAt == null))
        .Include(q => q.Comments.Where(c => c.DeletedAt == null))
        .SingleOrDefaultAsync(q => q.QuestionId == id && q.DeletedAt == null, ct);

    public async Task SaveQuestionAsync(Question question, CancellationToken ct)
    {
        db.ChangeTracker.DetectChanges();
        if (db.Entry(question).State != EntityState.Added)
        {
            foreach (var entry in db.ChangeTracker.Entries<ContentTag>().ToArray())
            {
                if (entry.State != EntityState.Added
                    && entry.Property(t => t.QuestionId).OriginalValue == question.QuestionId
                    && !question.ContentTags.Contains(entry.Entity))
                {
                    entry.State = EntityState.Deleted;
                }
            }
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (question.DeletedAt != null)
        {
            var orphanSeriesItems = await db.SeriesItems
                .Where(i => i.QuestionId == question.QuestionId)
                .ToListAsync(ct);
            if (orphanSeriesItems.Count > 0)
                db.SeriesItems.RemoveRange(orphanSeriesItems);
        }
        await db.SaveChangesAsync(ct);
        await db.Entry(question).ReloadAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task<QuestionPage> ListQuestionsAsync(GetQuestionsListQuery request, CancellationToken ct)
    {
        var query = db.Questions.AsNoTracking()
            .Include(q => q.ContentTags)
            .Include(q => q.Answers)
            .Include(q => q.Comments)
            .Where(q => q.DeletedAt == null);

        if (request.Mine && request.CurrentUserId.HasValue)
        {
            query = query.Where(q => q.AuthorUserId == request.CurrentUserId.Value);
            if (!string.IsNullOrWhiteSpace(request.Status))
            {
                var normalizedStatus = request.Status.Trim().ToUpperInvariant();
                query = query.Where(q => q.Status == normalizedStatus);
            }
        }
        else if (request.IsPrivileged && !string.IsNullOrWhiteSpace(request.Status))
        {
            var normalizedStatus = request.Status.Trim().ToUpperInvariant();
            query = query.Where(q => q.Status == normalizedStatus);
        }
        else
        {
            // Public feed: strictly only published / active questions for all users (including privileged users on feed)
            query = query.Where(q => q.Status == "OPEN" || q.Status == "RESOLVED" || q.Status == "CLOSED");
        }

        if (request.CourseId.HasValue)
        {
            query = query.Where(q => q.CourseId == request.CourseId.Value);
        }

        if (request.SemanticTagId.HasValue)
        {
            query = query.Where(q => q.ContentTags.Any(t => t.SemanticTagId == request.SemanticTagId.Value));
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var sanitizedSearch = request.Search.Trim()
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");
            var pattern = $"%{sanitizedSearch}%";

            query = query.Where(q => EF.Functions.ILike(q.Title, pattern, "\\")
                                  || EF.Functions.ILike(q.Body, pattern, "\\"));
        }

        var sortedQuery = (request.SortBy?.ToLowerInvariant()) switch
        {
            "oldest" or "createdat_asc" or "created_at_asc" => query.OrderByDescending(q => q.IsPinned).ThenBy(q => q.CreatedAt).ThenBy(q => q.QuestionId),
            "views" or "upvotes" => query.OrderByDescending(q => q.IsPinned).ThenByDescending(q => q.ViewCount).ThenByDescending(q => q.CreatedAt),
            "answers" => query.OrderByDescending(q => q.IsPinned).ThenByDescending(q => q.Answers.Count(a => a.DeletedAt == null)).ThenByDescending(q => q.CreatedAt),
            _ => query.OrderByDescending(q => q.IsPinned).ThenByDescending(q => q.CreatedAt).ThenByDescending(q => q.QuestionId)
        };

        var total = await sortedQuery.CountAsync(ct);

        var rawItems = await sortedQuery
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(q => new
            {
                q.QuestionId,
                q.AuthorUserId,
                q.CourseId,
                q.Title,
                q.Body,
                q.IsAnonymous,
                q.IsPinned,
                q.AreCommentsLocked,
                q.Status,
                q.ViewCount,
                AnswerCount = q.Answers.Count(a => a.DeletedAt == null),
                CommentCount = q.Comments.Count(c => c.DeletedAt == null),
                HasBestAnswer = q.BestAnswerId != null,
                q.BestAnswerId,
                q.ResolvedAt,
                q.CreatedAt,
                q.UpdatedAt,
                SemanticTagIds = q.ContentTags.Select(t => t.SemanticTagId).Order().ToArray()
            })
            .ToListAsync(ct);

        var items = rawItems.Select(q =>
        {
            var isAuthor = request.CurrentUserId.HasValue && request.CurrentUserId.Value == q.AuthorUserId;
            var canViewAuthor = !q.IsAnonymous || isAuthor || request.IsPrivileged;
            var authorId = canViewAuthor ? (long?)q.AuthorUserId : null;
            var authorName = canViewAuthor ? null : AnonymousAuthorName;

            return new QuestionListItemDto(
                q.QuestionId,
                authorId,
                authorName,
                q.CourseId,
                q.Title,
                q.Body,
                q.IsAnonymous,
                q.IsPinned,
                q.AreCommentsLocked,
                q.Status,
                q.ViewCount,
                q.AnswerCount,
                q.CommentCount,
                q.HasBestAnswer,
                q.BestAnswerId,
                q.ResolvedAt,
                q.CreatedAt,
                q.UpdatedAt,
                q.SemanticTagIds);
        }).ToList();

        return new QuestionPage(items, total, request.PageNumber, request.PageSize);
    }

    public async Task IncrementViewCountAsync(long questionId, CancellationToken ct)
    {
        await db.Questions
            .Where(q => q.QuestionId == questionId)
            .ExecuteUpdateAsync(s => s.SetProperty(q => q.ViewCount, q => q.ViewCount + 1), ct);
    }

    // Answers
    public void AddAnswer(Answer answer) => db.Answers.Add(answer);

    public Task<Answer?> FindAnswerAsync(long id, CancellationToken ct) => db.Answers
        .Include(a => a.Question)
        .SingleOrDefaultAsync(a => a.AnswerId == id && a.DeletedAt == null, ct);

    public async Task SaveAnswerAsync(Answer answer, CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<AnswerDto>> ListAnswersByQuestionAsync(GetAnswersByQuestionQuery request, CancellationToken ct)
    {
        var question = await db.Questions.AsNoTracking()
            .SingleOrDefaultAsync(q => q.QuestionId == request.QuestionId && q.DeletedAt == null, ct);

        var bestAnswerId = question?.BestAnswerId;

        var answers = await db.Answers.AsNoTracking()
            .Include(a => a.Comments.Where(c => c.DeletedAt == null))
            .Where(a => a.QuestionId == request.QuestionId && a.DeletedAt == null)
            .OrderByDescending(a => a.AnswerId == bestAnswerId)
            .ThenByDescending(a => a.IsModeratorVerified)
            .ThenBy(a => a.CreatedAt)
            .ToListAsync(ct);

        return answers.Select(a =>
        {
            var isAuthor = request.CurrentUserId.HasValue && request.CurrentUserId.Value == a.AuthorUserId;
            var canViewAuthor = !a.IsAnonymous || isAuthor || request.IsPrivileged;
            var authorId = canViewAuthor ? (long?)a.AuthorUserId : null;
            var authorName = canViewAuthor ? null : AnonymousAuthorName;

            return new AnswerDto(
                a.AnswerId,
                a.QuestionId,
                authorId,
                authorName,
                a.Body,
                a.IsAnonymous,
                a.IsModeratorVerified,
                a.VerifiedByStaffId,
                a.VerifiedAt,
                a.Status,
                a.AnswerId == bestAnswerId,
                a.CreatedAt,
                a.UpdatedAt,
                a.Comments.Count);
        }).ToList();
    }

    // Comments
    public void AddComment(Comment comment) => db.Comments.Add(comment);

    public Task<Comment?> FindCommentAsync(long id, CancellationToken ct) => db.Comments
        .Include(c => c.Question)
        .Include(c => c.Answer)
        .SingleOrDefaultAsync(c => c.CommentId == id && c.DeletedAt == null, ct);

    public async Task SaveCommentAsync(Comment comment, CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<CommentDto>> ListCommentsByQuestionAsync(GetCommentsByQuestionQuery request, CancellationToken ct)
    {
        var comments = await db.Comments.AsNoTracking()
            .Include(c => c.Replies.Where(r => r.DeletedAt == null))
            .Where(c => c.QuestionId == request.QuestionId && c.ParentCommentId == null && c.DeletedAt == null)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync(ct);

        return comments.Select(c => MapComment(c, request.CurrentUserId, request.IsPrivileged)).ToList();
    }

    public async Task<IReadOnlyList<CommentDto>> ListCommentsByAnswerAsync(GetCommentsByAnswerQuery request, CancellationToken ct)
    {
        var comments = await db.Comments.AsNoTracking()
            .Include(c => c.Replies.Where(r => r.DeletedAt == null))
            .Where(c => c.AnswerId == request.AnswerId && c.ParentCommentId == null && c.DeletedAt == null)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync(ct);

        return comments.Select(c => MapComment(c, request.CurrentUserId, request.IsPrivileged)).ToList();
    }

    private static CommentDto MapComment(Comment c, long? currentUserId, bool isPrivileged)
    {
        var isAuthor = currentUserId.HasValue && currentUserId.Value == c.AuthorUserId;
        var canViewAuthor = !c.IsAnonymous || isAuthor || isPrivileged;
        var authorId = canViewAuthor ? (long?)c.AuthorUserId : null;
        var authorName = canViewAuthor ? null : AnonymousAuthorName;

        var replies = c.Replies?.Select(r => MapComment(r, currentUserId, isPrivileged)).ToList();

        return new CommentDto(
            c.CommentId,
            c.QuestionId,
            c.AnswerId,
            authorId,
            authorName,
            c.ParentCommentId,
            c.Body,
            c.IsAnonymous,
            c.Status,
            c.CreatedAt,
            c.UpdatedAt,
            replies);
    }
}
