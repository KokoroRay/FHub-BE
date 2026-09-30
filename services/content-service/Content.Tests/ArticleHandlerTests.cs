using Content.Application.DTOs.Articles;
using Content.Application.Features.Commands.Articles;
using Content.Application.Features.Queries.Articles;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using Content.Infrastructure.Security;
using Moq;

namespace Content.Tests;

public sealed class ArticleHandlerTests
{
    private readonly Mock<IArticleRepository> repository = new();
    private ArticleHandlers Handler => new(repository.Object, new RichTextSanitizer(), TimeProvider.System);
    private static ArticleRequest Request(string status = "DRAFT", long[]? ids = null) => new(" Title ", "<p>Hello <b>world</b></p>", Status: status, SemanticTagIds: ids);
    private Article Existing(string status = "DRAFT", long author = 1, bool deleted = false)
    {
        var a = new Article { ArticleId = 10, AuthorUserId = author, Version = 7, Title = "Old", Content = "<p>Existing</p>",
            Status = status, DeletedAt = deleted ? DateTime.UtcNow : null };
        repository.Setup(r => r.FindAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(a);
        return a;
    }
    [Theory]
    [InlineData("DRAFT", false)]
    [InlineData("PUBLISHED", true)]
    public async Task Create_sets_author_timestamps_tags_and_status(string status, bool published)
    {
        Article? saved = null;
        repository.Setup(r => r.Add(It.IsAny<Article>())).Callback<Article>(a => saved = a);
        var dto = await Handler.Handle(new CreateArticleCommand(1, Request(status, [2, 3])), default);
        Assert.Equal(1, dto.AuthorUserId);
        Assert.Equal("Title", dto.Title);
        Assert.Equal(published, dto.PublishedAt.HasValue);
        Assert.Equal(new long[] { 2, 3 }, dto.SemanticTagIds);
        Assert.All(saved!.ContentTags, t => Assert.Equal(1, t.AssignedByUserId));
        repository.Verify(r => r.SaveAsync(saved, It.IsAny<CancellationToken>()), Times.Once);
    }
    [Fact]
    public async Task Update_publishes_and_replaces_tags_without_changing_author_or_created_at()
    {
        var a = Existing();
        a.ContentTags.Add(new ContentTag { SemanticTagId = 2, ArticleId = 10 });
        var created = a.CreatedAt;
        var dto = await Handler.Handle(new UpdateArticleCommand(1, 10, 7, Request("PUBLISHED", [3])), default);
        Assert.Equal(new long[] { 3 }, dto.SemanticTagIds);
        Assert.NotNull(dto.PublishedAt);
        Assert.Equal(created, dto.CreatedAt);
        Assert.Equal(1, dto.AuthorUserId);
    }
    [Fact]
    public async Task Update_keeps_first_publication_time_and_moderation_flags()
    {
        var a = Existing("PUBLISHED"); a.PublishedAt = new DateTime(2025, 1, 1); a.AreCommentsLocked = true;
        var dto = await Handler.Handle(new UpdateArticleCommand(1, 10, 7, Request("PUBLISHED")), default);
        Assert.Equal(a.PublishedAt, dto.PublishedAt); Assert.True(dto.AreCommentsLocked);
    }
    [Theory]
    [InlineData(2, 7, "DRAFT", "DRAFT", "FORBIDDEN")]
    [InlineData(1, 6, "DRAFT", "DRAFT", "VERSION_CONFLICT")]
    [InlineData(1, 7, "HIDDEN", "PUBLISHED", "ARTICLE_LOCKED")]
    [InlineData(1, 7, "PUBLISHED", "DRAFT", "INVALID_TRANSITION")]
    public async Task Update_rejects_invalid_ownership_version_or_state(long user, uint version, string oldStatus, string status, string code)
    {
        Existing(oldStatus);
        var ex = await Assert.ThrowsAsync<ArticleException>(() => Handler.Handle(new UpdateArticleCommand(user, 10, version, Request(status)), default));
        Assert.Equal(code, ex.Code);
        repository.Verify(r => r.SaveAsync(It.IsAny<Article>(), It.IsAny<CancellationToken>()), Times.Never);
    }
    [Theory]
    [InlineData(1, 7, false, null)]
    [InlineData(2, 7, false, "FORBIDDEN")]
    [InlineData(1, 6, false, "VERSION_CONFLICT")]
    [InlineData(1, 7, true, "NOT_FOUND")]
    public async Task Delete_enforces_ownership_version_and_soft_deletion(long user, uint version, bool deleted, string? code)
    {
        var a = Existing(deleted: deleted);
        if (code is null)
        {
            await Handler.Handle(new DeleteArticleCommand(user, 10, version), default);
            Assert.NotNull(a.DeletedAt);
            repository.Verify(r => r.SaveAsync(a, It.IsAny<CancellationToken>()), Times.Once);
        }
        else
        {
            var ex = await Assert.ThrowsAsync<ArticleException>(() => Handler.Handle(new DeleteArticleCommand(user, 10, version), default));
            Assert.Equal(code, ex.Code);
            repository.Verify(r => r.SaveAsync(It.IsAny<Article>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
    [Theory]
    [InlineData("DRAFT", 1, false, true)]
    [InlineData("DRAFT", 2, false, false)]
    [InlineData("PUBLISHED", 2, false, true)]
    [InlineData("HIDDEN", 1, false, false)]
    [InlineData("PUBLISHED", 1, true, false)]
    public async Task Detail_respects_visibility(string status, long user, bool deleted, bool visible)
    {
        Existing(status, deleted: deleted);
        if (visible) Assert.Equal(10, (await Handler.Handle(new GetArticleQuery(user, 10), default)).ArticleId);
        else Assert.Equal("NOT_FOUND", (await Assert.ThrowsAsync<ArticleException>(() => Handler.Handle(new GetArticleQuery(user, 10), default))).Code);
    }
    [Fact]
    public async Task Missing_article_is_not_found_for_get_update_delete()
    {
        Assert.Equal("NOT_FOUND", (await Assert.ThrowsAsync<ArticleException>(() => Handler.Handle(new GetArticleQuery(1, 10), default))).Code);
        Assert.Equal("NOT_FOUND", (await Assert.ThrowsAsync<ArticleException>(() => Handler.Handle(new UpdateArticleCommand(1, 10, 7, Request()), default))).Code);
        Assert.Equal("NOT_FOUND", (await Assert.ThrowsAsync<ArticleException>(() => Handler.Handle(new DeleteArticleCommand(1, 10, 7), default))).Code);
    }
    [Fact]
    public async Task List_passes_filters_and_cancellation_to_repository()
    {
        using var cts = new CancellationTokenSource();
        var query = new GetArticlesQuery(1, "LINQ", SemanticTagId: 2, Mine: true, Status: "DRAFT");
        var page = new ArticlePage([], 0, 1, 20);
        repository.Setup(r => r.ListAsync(query, cts.Token)).ReturnsAsync(page);
        Assert.Same(page, await Handler.Handle(query, cts.Token));
    }
    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("<p>&nbsp;\u200b</p>")]
    [InlineData("<img src='javascript:alert(1)'>")]
    public async Task Create_rejects_content_empty_after_sanitizing(string html)
    {
        var ex = await Assert.ThrowsAsync<ArticleException>(() => Handler.Handle(new CreateArticleCommand(1, Request() with { Content = html }), default));
        Assert.Equal("INVALID_CONTENT", ex.Code);
        repository.Verify(r => r.Add(It.IsAny<Article>()), Times.Never);
    }
}
