using Governance.Application.Features.Queries.Reports;
using Governance.Domain.Entities;
using Governance.Infrastructure.Persistence.Context;
using Governance.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Governance.Tests.Repositories;

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TEST_POSTGRES_ADMIN")))
            Skip = "Set TEST_POSTGRES_ADMIN; tests create and remove their own isolated PostgreSQL database.";
    }
}

public sealed class GovernancePostgresFixture : IAsyncLifetime
{
    private readonly string database = "fhub_governance_test_" + Guid.NewGuid().ToString("N");
    private string? admin;
    private bool created;
    private string connectionString = "";
    public GovernanceDbContext Open() => new(new DbContextOptionsBuilder<GovernanceDbContext>().UseNpgsql(connectionString).Options);
    public async Task InitializeAsync()
    {
        admin = Environment.GetEnvironmentVariable("TEST_POSTGRES_ADMIN");
        if (string.IsNullOrWhiteSpace(admin)) return;
        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync();
        await new NpgsqlCommand($"CREATE DATABASE \"{database}\"", connection).ExecuteNonQueryAsync();
        created = true;
        connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = database, Pooling = false }.ConnectionString;
        await using var db = Open();
        await db.Database.EnsureCreatedAsync();
        // Local read projections represent events received from Content and Profile.
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE "Governance"."Read_Content_Questions" (
              "QuestionId" bigint PRIMARY KEY, "AuthorUserId" bigint NOT NULL, "Title" text NOT NULL,
              "Body" text, "Status" text NOT NULL, "DeletedAt" timestamp, "AreCommentsLocked" boolean NOT NULL DEFAULT false,
              "CreatedAt" timestamp NOT NULL DEFAULT now(), "UpdatedAt" timestamp NOT NULL DEFAULT now(),
              "CourseId" bigint, "IsPinned" boolean NOT NULL DEFAULT false, "ViewCount" integer NOT NULL DEFAULT 0);
            CREATE TABLE "Governance"."Read_Content_Articles" (
              "ArticleId" bigint PRIMARY KEY, "AuthorUserId" bigint, "AuthorStaffId" bigint, "Title" text NOT NULL,
              "Content" text, "Summary" text, "Status" text NOT NULL, "DeletedAt" timestamp,
              "AreCommentsLocked" boolean NOT NULL DEFAULT false, "ViewCount" integer NOT NULL DEFAULT 0,
              "CreatedAt" timestamp NOT NULL DEFAULT now(), "UpdatedAt" timestamp NOT NULL DEFAULT now());
            CREATE TABLE "Governance"."Read_Content_Answers" (
              "AnswerId" bigint PRIMARY KEY, "QuestionId" bigint NOT NULL, "AuthorUserId" bigint NOT NULL,
              "Body" text NOT NULL, "Status" text NOT NULL, "DeletedAt" timestamp,
              "CreatedAt" timestamp NOT NULL DEFAULT now(), "UpdatedAt" timestamp NOT NULL DEFAULT now());
            CREATE TABLE "Governance"."Read_Content_Comments" (
              "CommentId" bigint PRIMARY KEY, "AuthorUserId" bigint NOT NULL, "Body" text NOT NULL,
              "Status" text NOT NULL, "DeletedAt" timestamp,
              "CreatedAt" timestamp NOT NULL DEFAULT now(), "UpdatedAt" timestamp NOT NULL DEFAULT now());
            CREATE TABLE "Governance"."Read_Content_Workflows" (
              "WorkflowId" bigint PRIMARY KEY, "AuthorUserId" bigint NOT NULL, "Title" text, "Description" text,
              "Status" text, "DeletedAt" timestamp, "CreatedAt" timestamp NOT NULL DEFAULT now());
            CREATE TABLE "Governance"."Read_Profile_UserProfiles" ("UserId" bigint PRIMARY KEY, "FullName" text);
            INSERT INTO "Governance"."Read_Content_Questions" ("QuestionId","AuthorUserId","Title","Body","Status","CourseId","IsPinned") VALUES
              (1,10,'Question one','Need help','OPEN',20,true),(2,11,'Question two',NULL,'HIDDEN',21,false);
            INSERT INTO "Governance"."Read_Content_Articles" ("ArticleId","AuthorUserId","Title","Content","Summary","Status") VALUES
              (1,10,'Article one','Article body','Summary','PUBLISHED'),(2,11,'Article two',NULL,NULL,'HIDDEN');
            INSERT INTO "Governance"."Read_Content_Answers" ("AnswerId","QuestionId","AuthorUserId","Body","Status") VALUES (1,1,10,'Answer','PUBLISHED');
            INSERT INTO "Governance"."Read_Content_Comments" ("CommentId","AuthorUserId","Body","Status","DeletedAt") VALUES (1,10,'Comment','HIDDEN',now());
            INSERT INTO "Governance"."Read_Content_Workflows" ("WorkflowId","AuthorUserId","Title","Description","Status") VALUES (1,10,'Workflow','Steps','PUBLISHED');
            INSERT INTO "Governance"."Read_Profile_UserProfiles" VALUES (10,'Student Ten');
            """);
    }
    public async Task DisposeAsync()
    {
        if (!created || admin is null) return;
        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync();
        // The generated name is the only database this fixture can remove.
        await new NpgsqlCommand($"DROP DATABASE \"{database}\" WITH (FORCE)", connection).ExecuteNonQueryAsync();
    }
}

public sealed class PostgresModerationRepositoryTests(GovernancePostgresFixture fixture) : IClassFixture<GovernancePostgresFixture>
{
    private static readonly DateTime Now = new(2025, 1, 1);

    [PostgresFact]
    public async Task Reports_project_previews_actions_and_handle_missing_targets()
    {
        await using var db = fixture.Open();
        db.GovernanceAccounts.Add(new GovernanceAccount { GovernanceAccountId = 1, StaffId = 1, CreatedAt = Now, UpdatedAt = Now });
        await db.SaveChangesAsync();
        var repo = new ContentReportRepository(db);
        foreach (var type in new[] { "QUESTION", "DISCUSSION", "ARTICLE", "ANSWER", "COMMENT", "WORKFLOW", "UNKNOWN" })
        {
            var report = new ContentReport { ReporterUserId = 10, TargetType = type, TargetId = 1, ReasonCode = "SPAM", SubmittedAt = Now };
            db.ContentReports.Add(report); await repo.SaveChangesAsync();
            db.GovernanceActions.AddRange(
                new GovernanceAction { ContentReportId = report.ContentReportId, PerformedByGovernanceAccountId = 1, TargetType = type, ActionType = "WARN", Reason = "earlier", StartsAt = Now, CreatedAt = Now },
                new GovernanceAction { ContentReportId = report.ContentReportId, PerformedByGovernanceAccountId = 1, TargetType = type, ActionType = "WARN", Reason = "latest", StartsAt = Now, CreatedAt = Now.AddDays(1) });
            await repo.SaveChangesAsync();
            var detail = await repo.GetDetailByIdAsync(report.ContentReportId);
            Assert.NotNull(detail);
            Assert.Equal(type, detail.TargetType);
            Assert.NotNull(await repo.FindAsync(report.ContentReportId));
            Assert.NotNull(await repo.GetByIdAsync(report.ContentReportId));
            if (type == "UNKNOWN") Assert.Null(detail.ReportedContent);
            else { Assert.NotNull(detail.ReportedContent); Assert.Equal(1, detail.ReportedContent.TargetId); }
            Assert.Equal("latest", detail.Actions[0].Reason);
            report.Status = "RESOLVED"; await repo.UpdateAsync(report); await repo.SaveChangesAsync();
            Assert.Equal("RESOLVED", (await repo.FindAsync(report.ContentReportId))!.Status);
        }
        Assert.Null(await repo.GetDetailByIdAsync(long.MaxValue));
        Assert.Null(await repo.FindAsync(long.MaxValue));
        var filtered = await repo.ListAsync(new(1, " resolved ", " article ", " spam ", 0, 0));
        Assert.Equal(1, filtered.TotalCount); Assert.Equal(1, filtered.PageNumber); Assert.Equal(20, filtered.PageSize);
        foreach (var filter in new string?[] { null, "", "ALL", "all" })
        {
            var all = await repo.ListAsync(new(1, filter, filter, filter, 1, 500));
            Assert.Equal(7, all.TotalCount); Assert.Equal(100, all.PageSize);
        }
        Assert.Empty((await repo.ListAsync(new(1, Status: "PENDING"))).Items);
        Assert.Empty((await repo.ListAsync(new(1, PageNumber: 100))).Items);
    }

    [PostgresFact]
    public async Task Moderation_queries_filter_page_map_nulls_and_return_missing_content()
    {
        await using var db = fixture.Open();
        var repo = new CommunityModerationRepository(db);
        foreach (var type in new[] { "ARTICLE", " article ", "QUESTION", "DISCUSSION" })
        {
            var all = await repo.GetContentListAsync(type, "ALL", null, null, 1, 20);
            Assert.Equal(2, all.TotalCount); Assert.Equal(2, all.Items.Count);
            var second = await repo.GetContentListAsync(type, null, null, null, 2, 1);
            Assert.Equal(2, second.TotalCount); Assert.Single(second.Items);
            var filtered = await repo.GetContentListAsync(type, type.Trim().Equals("ARTICLE", StringComparison.OrdinalIgnoreCase) ? "PUBLISHED" : "OPEN", type.Trim().Equals("ARTICLE", StringComparison.OrdinalIgnoreCase) ? null : 20, "one", 1, 20);
            Assert.Single(filtered.Items);
            Assert.Empty((await repo.GetContentListAsync(type, null, 0, "nonexistent", 1, 20)).Items);
        }
        foreach (var type in new[] { "QUESTION", "DISCUSSION", "ARTICLE", "ANSWER", "COMMENT" })
        {
            var detail = await repo.GetContentDetailAsync($" {type.ToLowerInvariant()} ", 1);
            Assert.NotNull(detail); Assert.Equal(10, detail.AuthorUserId);
            Assert.Null(await repo.GetContentDetailAsync(type, long.MaxValue));
        }
        Assert.Null(await repo.GetContentDetailAsync("UNSUPPORTED", 1));
        Assert.False(await repo.LockUnlockDiscussionAsync(long.MaxValue, true, 1, null));
        Assert.False(await repo.PinUnpinDiscussionAsync(long.MaxValue, true, 1, null));
        foreach (var type in new[] { "ARTICLE", "ANSWER", "COMMENT", "WORKFLOW", "DISCUSSION" })
            Assert.False(await repo.HideUnhideContentAsync(type, long.MaxValue, true, 1, null));
        await Assert.ThrowsAsync<ArgumentException>(() => repo.HideUnhideContentAsync("UNSUPPORTED", 1, true, 1, null));
        Assert.False(await new ContentReportRepository(db).ApplyContentModerationActionAsync("UNSUPPORTED", 1, "HIDE_CONTENT"));
        Assert.False(await new ContentReportRepository(db).ApplyContentModerationActionAsync("ARTICLE", 1, "UNSUPPORTED"));
    }
}

