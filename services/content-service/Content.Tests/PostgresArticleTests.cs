using Content.Application.Features.Queries.Articles;
using Content.Domain.Entities;
using Content.Infrastructure.Persistence.Context;
using Content.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Content.Tests;

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TEST_POSTGRES_ADMIN")))
            Skip = "Set TEST_POSTGRES_ADMIN to a test PostgreSQL admin connection; an isolated database will be created and removed.";
    }
}

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly string name = "fhub_article_test_" + Guid.NewGuid().ToString("N");
    private string? admin;
    private bool created;
    public string ConnectionString { get; private set; } = "";
    public async Task InitializeAsync()
    {
        admin = Environment.GetEnvironmentVariable("TEST_POSTGRES_ADMIN");
        if (string.IsNullOrWhiteSpace(admin)) return;
        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync();
        await new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection).ExecuteNonQueryAsync();
        created = true;
        ConnectionString = new NpgsqlConnectionStringBuilder(admin) { Database = name, Pooling = false, Timezone = "UTC" }.ConnectionString;
        await using var testDb = new NpgsqlConnection(ConnectionString);
        await testDb.OpenAsync();
        await new NpgsqlCommand(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "db.sql")), testDb).ExecuteNonQueryAsync();
    }
    public async Task DisposeAsync()
    {
        if (!created || admin is null) return;
        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync();
        // Only the random database created by this fixture is ever removed.
        await new NpgsqlCommand($"DROP DATABASE \"{name}\" WITH (FORCE)", connection).ExecuteNonQueryAsync();
    }
    public ContentDbContext Open() => new(new DbContextOptionsBuilder<ContentDbContext>().UseNpgsql(ConnectionString).Options);
}

public sealed class PostgresArticleTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private static Article New(string title = "Postgres test", string status = "DRAFT", long author = 100)
        => new() { Title = title, Content = "<p>Body</p>", Status = status, AuthorUserId = author,
            CreatedAt = new DateTime(2025, 1, 1), UpdatedAt = new DateTime(2025, 1, 1) };
    [PostgresFact]
    public async Task Db_first_create_update_tags_trigger_and_delete()
    {
        await using var db = fixture.Open();
        var repo = new ArticleRepository(db);
        var article = New(); article.ContentTags.Add(new ContentTag { SemanticTagId = 1, AssignedAt = new DateTime(2025, 1, 1) });
        repo.Add(article); await repo.SaveAsync(article, default);
        Assert.True(article.ArticleId > 0); Assert.True(article.Version > 0);
        var oldVersion = article.Version;
        article.ContentTags.Clear(); article.ContentTags.Add(new ContentTag { SemanticTagId = 2, AssignedAt = new DateTime(2025, 1, 1) });
        await repo.SaveAsync(article, default);
        Assert.NotEqual(oldVersion, article.Version);
        Assert.True(article.UpdatedAt > new DateTime(2025, 1, 1));
        Assert.True(Math.Abs((DateTime.UtcNow - article.UpdatedAt).TotalSeconds) < 60);
        var ids = await db.ContentTags.Where(t => t.ArticleId == article.ArticleId).Select(t => t.SemanticTagId).ToArrayAsync();
        Assert.Equal(new long[] { 2 }, ids);
        Assert.False(await db.ContentTags.AnyAsync(t => t.ArticleId == null && t.SemanticTagId == 1));
        article.DeletedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
        await repo.SaveAsync(article, default);
        Assert.Null(await repo.FindAsync(article.ArticleId, default));
        Assert.True(await db.Articles.AnyAsync(a => a.ArticleId == article.ArticleId));
        Assert.True(await db.ContentTags.AnyAsync(t => t.ArticleId == article.ArticleId));
    }
    [PostgresFact]
    public async Task Concurrent_writes_roll_back_article_and_tag_changes()
    {
        await using var seed = fixture.Open();
        var article = New(); var seedRepo = new ArticleRepository(seed); seedRepo.Add(article); await seedRepo.SaveAsync(article, default);
        await using var first = fixture.Open(); await using var second = fixture.Open();
        var firstRepo = new ArticleRepository(first); var secondRepo = new ArticleRepository(second);
        var a = (await firstRepo.FindAsync(article.ArticleId, default))!;
        var b = (await secondRepo.FindAsync(article.ArticleId, default))!;
        a.Title = "winner"; await firstRepo.SaveAsync(a, default);
        b.Title = "loser"; b.ContentTags.Add(new ContentTag { SemanticTagId = 999, AssignedAt = new DateTime(2025, 1, 1) });
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => secondRepo.SaveAsync(b, default));
        await using var verify = fixture.Open();
        Assert.Equal("winner", (await verify.Articles.SingleAsync(x => x.ArticleId == article.ArticleId)).Title);
        Assert.False(await verify.ContentTags.AnyAsync(t => t.ArticleId == article.ArticleId));
    }
    [PostgresFact]
    public async Task List_filters_visibility_literal_search_tags_and_stable_pages()
    {
        await using var db = fixture.Open(); var repo = new ArticleRepository(db);
        const long author = 998877;
        foreach (var status in new[] { "DRAFT", "PUBLISHED", "HIDDEN", "PUBLISHED" })
        {
            var a = New("Literal 100%_\\ text", status, author);
            a.ContentTags.Add(new ContentTag { SemanticTagId = 12345, AssignedAt = new DateTime(2025, 1, 1) });
            repo.Add(a); await repo.SaveAsync(a, default);
        }
        var query = new GetArticlesQuery(1, "%_\\", author, 12345, PageSize: 1);
        var page1 = await repo.ListAsync(query, default);
        var page2 = await repo.ListAsync(query with { PageNumber = 2 }, default);
        Assert.Equal(2, page1.TotalCount); Assert.Single(page1.Items); Assert.Single(page2.Items);
        Assert.True(page1.Items[0].ArticleId > page2.Items[0].ArticleId);
        Assert.Equal(new long[] { 12345 }, page1.Items[0].SemanticTagIds);
        var drafts = await repo.ListAsync(new GetArticlesQuery(author, Mine: true, Status: "DRAFT"), default);
        Assert.Single(drafts.Items);
        var other = await repo.ListAsync(new GetArticlesQuery(1, Mine: true), default);
        Assert.DoesNotContain(other.Items, i => i.AuthorUserId == author);
    }
}
