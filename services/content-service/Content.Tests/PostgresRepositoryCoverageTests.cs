using Content.Application.Features.Queries.CourseReviews;
using Content.Application.Features.Queries.Questions;
using Content.Domain.Entities;
using Content.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Content.Tests;

public sealed class PostgresRepositoryCoverageTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private static readonly DateTime Now = new(2025, 1, 1);

    [PostgresFact]
    public async Task Course_reviews_filter_sort_paginate_and_protect_anonymous_authors()
    {
        await using var db = fixture.Open();
        var repo = new CourseReviewRepository(db);
        CourseReview Make(long author, short rating, string status = "PUBLISHED", bool deleted = false) => new()
        {
            AuthorUserId = author, CourseId = 900, SemesterCode = "FALL", AcademicYear = 2025,
            OverallRating = rating, DifficultyRating = rating, WorkloadRating = rating,
            ReviewContent = "Literal %_\\ review", SurvivalTips = "Practice", IsAnonymous = true,
            Status = status, CreatedAt = Now.AddDays(rating), UpdatedAt = Now,
            DeletedAt = deleted ? Now : null
        };
        var low = Make(900, 2); var high = Make(901, 5); var hidden = Make(900, 3, "HIDDEN");
        hidden.SemesterCode = "SPRING";
        foreach (var r in new[] { low, high, hidden, Make(902, 4, deleted: true) }) { repo.Add(r); await repo.SaveAsync(r, default); }
        Assert.True(await repo.ExistsForAuthorAndCourseTermAsync(900, 900, "FALL", 2025, null, default));
        Assert.False(await repo.ExistsForAuthorAndCourseTermAsync(901, 900, "FALL", 2025, high.CourseReviewId, default));
        Assert.Null(await repo.FindAsync(long.MaxValue, default));
        Assert.NotNull(await repo.FindAsync(low.CourseReviewId, default));

        var query = new GetCourseReviewsListQuery(null, CourseId: 900, SemesterCode: " fall ", AcademicYear: 2025, MinRating: 1, MaxRating: 5, Search: "%_\\", PageSize: 1);
        foreach (var sort in new[] { "oldest", "createdat_asc", "rating_desc", "rating_asc", "difficulty_desc", "workload_desc", "newest", null })
        {
            var page = await repo.ListAsync(query with { SortBy = sort }, default);
            Assert.Equal(2, page.TotalCount);
            var item = Assert.Single(page.Items);
            Assert.Null(item.AuthorUserId);
            Assert.Equal(sort is "oldest" or "createdat_asc" or "rating_asc" ? low.CourseReviewId : high.CourseReviewId, item.CourseReviewId);
            var second = await repo.ListAsync(query with { SortBy = sort, PageNumber = 2 }, default);
            Assert.NotEqual(item.CourseReviewId, Assert.Single(second.Items).CourseReviewId);
        }
        var mine = await repo.ListAsync(new(900, CourseId: 900, Mine: true), default);
        Assert.Equal(2, mine.TotalCount);
        Assert.All(mine.Items, r => Assert.Equal(900L, r.AuthorUserId));
        var guestMine = await repo.ListAsync(new(null, CourseId: 900, Mine: true), default);
        Assert.Equal(2, guestMine.TotalCount);
        var empty = await repo.ListAsync(query with { SemanticTagId = long.MaxValue }, default);
        Assert.Empty(empty.Items);

        low.ContentTags.Add(new ContentTag { SemanticTagId = 810, AssignedAt = Now });
        await repo.SaveAsync(low, default);
        low.ContentTags.Clear();
        low.ContentTags.Add(new ContentTag { SemanticTagId = 811, AssignedAt = Now });
        await repo.SaveAsync(low, default);
        Assert.False(await db.ContentTags.AnyAsync(t => t.CourseReviewId == low.CourseReviewId && t.SemanticTagId == 810));
        var tagged = await repo.ListAsync(new(900, CourseId: 900, SemanticTagId: 811), default);
        Assert.Equal(new long[] { 811 }, Assert.Single(tagged.Items).SemanticTagIds);
    }

    [PostgresFact]
    public async Task Questions_answers_comments_preserve_visibility_counts_and_soft_delete()
    {
        await using var db = fixture.Open();
        var repo = new QuestionRepository(db);
        var question = new Question { AuthorUserId = 800, CourseId = 800, Title = "Literal %_\\", Body = "Question body", IsAnonymous = true, CreatedAt = Now, UpdatedAt = Now };
        repo.AddQuestion(question); await repo.SaveQuestionAsync(question, default);
        var hidden = new Question { AuthorUserId = 800, CourseId = 800, Title = "Hidden", Body = "hidden", Status = "HIDDEN", CreatedAt = Now, UpdatedAt = Now };
        repo.AddQuestion(hidden); await repo.SaveQuestionAsync(hidden, default);
        var answer = new Answer { QuestionId = question.QuestionId, AuthorUserId = 800, Body = "Answer", IsAnonymous = true, CreatedAt = Now, UpdatedAt = Now };
        repo.AddAnswer(answer); await repo.SaveAnswerAsync(answer, default);
        var comment = new Comment { QuestionId = question.QuestionId, AuthorUserId = 800, Body = "Comment", IsAnonymous = true, CreatedAt = Now, UpdatedAt = Now };
        repo.AddComment(comment); await repo.SaveCommentAsync(comment, default);
        var reply = new Comment { ParentCommentId = comment.CommentId, QuestionId = question.QuestionId, AuthorUserId = 801, Body = "Reply", CreatedAt = Now, UpdatedAt = Now };
        repo.AddComment(reply); await repo.SaveCommentAsync(reply, default);
        var answerComment = new Comment { AnswerId = answer.AnswerId, AuthorUserId = 800, Body = "Answer comment", CreatedAt = Now, UpdatedAt = Now };
        repo.AddComment(answerComment); await repo.SaveCommentAsync(answerComment, default);
        question.BestAnswerId = answer.AnswerId;
        question.ContentTags.Add(new ContentTag { SemanticTagId = 800, AssignedAt = Now });
        await repo.SaveQuestionAsync(question, default);
        await repo.IncrementViewCountAsync(question.QuestionId, default);
        foreach (var sort in new[] { "oldest", "createdat_asc", "created_at_asc", "views", "upvotes", "answers", null })
        {
            var page = await repo.ListQuestionsAsync(new(null, CourseId: 800, Status: " open ", SemanticTagId: 800, Search: "%_\\", SortBy: sort), default);
            var item = Assert.Single(page.Items);
            Assert.Null(item.AuthorUserId); Assert.NotNull(item.AuthorDisplayName);
            Assert.Equal(1, item.ViewCount); Assert.Equal(1, item.AnswerCount); Assert.Equal(2, item.CommentCount);
            Assert.True(item.HasBestAnswer);
        }
        foreach (var (viewer, privileged) in new[] { ((long?)800, false), ((long?)999, true), ((long?)null, false) })
        {
            var answers = await repo.ListAnswersByQuestionAsync(new(viewer, question.QuestionId, privileged), default);
            Assert.Equal(viewer == 800 || privileged ? 800L : (long?)null, Assert.Single(answers).AuthorUserId);
            var comments = await repo.ListCommentsByQuestionAsync(new(viewer, question.QuestionId, privileged), default);
            var root = Assert.Single(comments);
            Assert.Equal(viewer == 800 || privileged ? 800L : (long?)null, root.AuthorUserId);
            Assert.Single(root.Replies!);
        }
        Assert.Single(await repo.ListCommentsByAnswerAsync(new(null, answer.AnswerId), default));
        Assert.Empty(await repo.ListAnswersByQuestionAsync(new(null, long.MaxValue), default));
        var mine = await repo.ListQuestionsAsync(new(800, CourseId: 800, Mine: true), default);
        Assert.Equal(2, mine.TotalCount);
        Assert.NotNull(await repo.FindQuestionWithDetailsAsync(question.QuestionId, default));
        Assert.NotNull(await repo.FindAnswerAsync(answer.AnswerId, default));
        Assert.NotNull(await repo.FindCommentAsync(comment.CommentId, default));
        question.ContentTags.Clear(); await repo.SaveQuestionAsync(question, default);
        Assert.False(await db.ContentTags.AnyAsync(t => t.QuestionId == question.QuestionId));
        question.DeletedAt = answer.DeletedAt = comment.DeletedAt = Now;
        await repo.SaveQuestionAsync(question, default);
        Assert.Null(await repo.FindQuestionAsync(question.QuestionId, default));
        Assert.Null(await repo.FindAnswerAsync(answer.AnswerId, default));
        Assert.Null(await repo.FindCommentAsync(comment.CommentId, default));
    }
}

