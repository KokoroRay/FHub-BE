using Content.Application.Features.Queries.Series;
using Content.Application.Features.Queries.Workflows;
using Content.Application.Features.Queries.StudyMaterials;
using Content.Application.Features.Queries.Answers;
using Content.Domain.Entities;
using Content.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Content.Tests;

public sealed class PostgresPublishingRepositoryTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private static readonly DateTime Now = new(2025, 1, 1);

    [PostgresFact]
    public async Task Workflow_publishing_replaces_steps_tags_and_filters_visibility_and_sort_order()
    {
        await using var db = fixture.Open();
        var repo = new WorkflowRepository(db);
        var workflow = new Workflow { AuthorUserId = 700, CourseId = 700, Title = "A literal %_\\", Summary = "Summary", CreatedAt = Now, UpdatedAt = Now };
        workflow.WorkflowSteps.Add(new WorkflowStep { StepNumber = 1, Title = "First", Content = "Step body", CreatedAt = Now, UpdatedAt = Now });
        workflow.ContentTags.Add(new ContentTag { SemanticTagId = 700, AssignedAt = Now });
        repo.Add(workflow); await repo.SaveAsync(workflow, default);
        Assert.NotNull(await repo.FindAsync(workflow.WorkflowId, default));
        Assert.Null(await repo.FindAsync(long.MaxValue, default));
        Assert.Empty((await repo.ListAsync(new(701), default)).Items);
        Assert.Single((await repo.ListAsync(new(700, Mine: true), default)).Items);
        var removedStep = workflow.WorkflowSteps.Single().WorkflowStepId;
        workflow.WorkflowSteps.Clear(); workflow.ContentTags.Clear();
        workflow.WorkflowSteps.Add(new WorkflowStep { StepNumber = 1, Title = "Replacement", Content = "New body", CreatedAt = Now, UpdatedAt = Now });
        workflow.ContentTags.Add(new ContentTag { SemanticTagId = 701, AssignedAt = Now });
        workflow.Status = "PUBLISHED"; workflow.PublishedAt = Now;
        await repo.SaveAsync(workflow, default);
        Assert.False(await db.WorkflowSteps.AnyAsync(x => x.WorkflowStepId == removedStep));
        Assert.False(await db.ContentTags.AnyAsync(x => x.WorkflowId == workflow.WorkflowId && x.SemanticTagId == 700));
        var second = new Workflow { AuthorUserId = 701, CourseId = 700, Title = "Z literal %_\\", Status = "PUBLISHED", PublishedAt = Now.AddDays(1), CreatedAt = Now.AddDays(1), UpdatedAt = Now };
        repo.Add(second); await repo.SaveAsync(second, default);
        foreach (var sort in new[] { "createdat_asc", "title_asc", "title_desc", "published_desc", null })
        {
            var page = await repo.ListAsync(new(799, CourseId: 700, Search: "%_\\", PageSize: 1, SortBy: sort), default);
            Assert.Equal(2, page.TotalCount);
            Assert.Equal(sort is "createdat_asc" or "title_asc" ? workflow.WorkflowId : second.WorkflowId, Assert.Single(page.Items).WorkflowId);
        }
        workflow.DeletedAt = Now; await repo.SaveAsync(workflow, default);
        Assert.Null(await repo.FindAsync(workflow.WorkflowId, default));
        Assert.Empty((await repo.ListAsync(new(700, Mine: true), default)).Items);
    }

    [PostgresFact]
    public async Task Series_items_can_be_added_reordered_removed_and_public_lists_exclude_drafts()
    {
        await using var db = fixture.Open();
        var repo = new SeriesRepository(db);
        var series = new Series { AuthorUserId = 600, Title = "A literal %_\\", Description = "Series", CreatedAt = Now, UpdatedAt = Now };
        repo.Add(series); await repo.SaveAsync(series, default);
        Assert.NotNull(await repo.FindAsync(series.SeriesId, default));
        Assert.Null(await repo.FindAsync(long.MaxValue, default));
        Assert.Empty((await repo.ListAsync(new(699), default)).Items);
        Assert.Single((await repo.ListAsync(new(600, Mine: true), default)).Items);
        var workflow = new Workflow { AuthorUserId = 600, Title = "Workflow", CreatedAt = Now, UpdatedAt = Now };
        db.Workflows.Add(workflow); await db.SaveChangesAsync();
        var item = new SeriesItem { SeriesId = series.SeriesId, WorkflowId = workflow.WorkflowId, Position = 1, AddedAt = Now };
        await repo.AddItemAsync(item, default);
        await repo.ReorderItemsAsync(series.SeriesId, new[] { (item.SeriesItemId, 3), (long.MaxValue, 7) }, default);
        Assert.Equal(3, (await db.SeriesItems.SingleAsync()).Position);
        series.Status = "PUBLISHED"; series.PublishedAt = Now; await repo.SaveAsync(series, default);
        var second = new Series { AuthorUserId = 601, Title = "Z literal %_\\", Status = "PUBLISHED", PublishedAt = Now.AddDays(1), CreatedAt = Now.AddDays(1), UpdatedAt = Now };
        repo.Add(second); await repo.SaveAsync(second, default);
        foreach (var sort in new[] { "title_asc", "title_desc", "published_desc", null })
        {
            var page = await repo.ListAsync(new(699, Search: "%_\\", PageSize: 1, SortBy: sort), default);
            Assert.Equal(2, page.TotalCount);
            Assert.Equal(sort == "title_asc" ? series.SeriesId : second.SeriesId, Assert.Single(page.Items).SeriesId);
        }
        await repo.RemoveItemAsync(item.SeriesItemId, default); await repo.RemoveItemAsync(long.MaxValue, default);
        Assert.Empty(await db.SeriesItems.ToListAsync());
        series.DeletedAt = Now; await repo.SaveAsync(series, default);
        Assert.Null(await repo.FindAsync(series.SeriesId, default));
    }

    [PostgresFact]
    public async Task Materials_preserve_tags_filter_search_and_increment_downloads_only_while_visible()
    {
        await using var db = fixture.Open();
        var repo = new StudyMaterialRepository(db);
        var material = new StudyMaterial { UploaderUserId = 500, CourseId = 500, Title = "A literal %_\\", Description = "Description", MaterialType = "LINK", ExternalUrl = "https://example.com", CreatedAt = Now, UpdatedAt = Now };
        material.ContentTags.Add(new ContentTag { SemanticTagId = 500, AssignedAt = Now });
        repo.Add(material); await repo.SaveAsync(material, default);
        Assert.NotNull(await repo.FindAsync(material.StudyMaterialId, default));
        material.ContentTags.Clear(); material.ContentTags.Add(new ContentTag { SemanticTagId = 501, AssignedAt = Now });
        await repo.SaveAsync(material, default);
        Assert.False(await db.ContentTags.AnyAsync(x => x.StudyMaterialId == material.StudyMaterialId && x.SemanticTagId == 500));
        await repo.IncrementDownloadCountAsync(material.StudyMaterialId, default);
        var second = new StudyMaterial { UploaderUserId = 501, CourseId = 500, Title = "Z literal %_\\", MaterialType = "LINK", ExternalUrl = "https://example.com", CreatedAt = Now.AddDays(1), UpdatedAt = Now };
        repo.Add(second); await repo.SaveAsync(second, default);
        foreach (var sort in new[] { "createdat_asc", "title_asc", "title_desc", "downloads_desc", null })
        {
            var page = await repo.ListAsync(new(599, CourseId: 500, MaterialType: " link ", Search: "%_\\", PageSize: 1, SortBy: sort), default);
            Assert.Equal(2, page.TotalCount);
            Assert.Equal(sort is "createdat_asc" or "title_asc" or "downloads_desc" ? material.StudyMaterialId : second.StudyMaterialId, Assert.Single(page.Items).StudyMaterialId);
        }
        Assert.Single((await repo.ListAsync(new(500, Mine: true, SemanticTagId: 501), default)).Items);
        material.DeletedAt = Now; await repo.SaveAsync(material, default);
        Assert.Null(await repo.FindAsync(material.StudyMaterialId, default));
        await repo.IncrementDownloadCountAsync(material.StudyMaterialId, default);
        await db.Entry(material).ReloadAsync(); Assert.Equal(1, material.DownloadCount);
    }

    [PostgresFact]
    public async Task Answer_repository_persists_edits_and_lists_only_published_non_deleted_answers()
    {
        await using var db = fixture.Open();
        var repo = new AnswerRepository(db);
        var question = new Question { AuthorUserId = 400, Title = "Question", Body = "Body", CreatedAt = Now, UpdatedAt = Now };
        repo.AddQuestion(question); await repo.SaveQuestionAsync(question, default);
        Assert.NotNull(await repo.FindQuestionAsync(question.QuestionId, default));
        var answer = new Answer { QuestionId = question.QuestionId, AuthorUserId = 400, Body = "First body", Status = "PUBLISHED", CreatedAt = Now, UpdatedAt = Now };
        repo.AddAnswer(answer); await repo.SaveAnswerAsync(answer, default);
        answer.Body = "Updated body"; answer.IsModeratorVerified = true;
        await repo.SaveAnswerAsync(answer, default);
        Assert.Equal("Updated body", (await repo.FindAnswerAsync(answer.AnswerId, default))!.Body);
        var page = await repo.ListAnswersAsync(new(400, question.QuestionId), default);
        Assert.Equal(1, page.TotalCount); Assert.True(Assert.Single(page.Items).IsModeratorVerified);
        answer.Status = "HIDDEN"; await repo.SaveAnswerAsync(answer, default);
        Assert.Empty((await repo.ListAnswersAsync(new(400, question.QuestionId), default)).Items);
        answer.DeletedAt = question.DeletedAt = Now;
        await repo.SaveAnswerAsync(answer, default);
        Assert.Null(await repo.FindAnswerAsync(answer.AnswerId, default)); Assert.Null(await repo.FindQuestionAsync(question.QuestionId, default));
    }
}
