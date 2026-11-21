using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Infrastructure.Persistence.Context;
using Governance.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Governance.Tests.Repositories;

public sealed class RepositoryFilterTests
{
    private static GovernanceDbContext Open() => new(new DbContextOptionsBuilder<GovernanceDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task Audit_filters_and_export_respect_actor_time_range_order_and_limit()
    {
        await using var db = Open();
        var repo = new AuditLogRepository(db);
        var now = DateTime.UtcNow;
        await repo.AddAsync(new AuditLog { AuditLogId = 1, GovernanceAccountId = 10, ActionType = "DELETE", EntityType = "USER", EntityId = 42, CreatedAt = now, IpAddress = "127.0.0.1", NewValues = "new", OldValues = "old" });
        await repo.AddAsync(new AuditLog { AuditLogId = 2, GovernanceAccountId = 11, ActionType = "UPDATE", EntityType = "REPORT", CreatedAt = now.AddDays(-10) });
        var filter = new AuditLogFilterParameters(" delete ", " user ", 10, now.AddMinutes(-1), now.AddMinutes(1), " 127.0 ");
        var result = await repo.GetPagedAsync(filter);
        Assert.Equal(1, result.TotalCount); Assert.Equal(1, Assert.Single(result.Items).AuditLogId);
        foreach (var term in new[] { "delete", "user", "new", "old", "127.0" }) Assert.Single((await repo.GetPagedAsync(new(SearchTerm: term))).Items);
        Assert.Empty((await repo.GetPagedAsync(new(SearchTerm: "missing"))).Items);
        var page = await repo.GetPagedAsync(new(PageNumber: 2, PageSize: 1));
        Assert.Equal(2, page.TotalCount); Assert.Equal(2, Assert.Single(page.Items).AuditLogId);
        var export = await repo.GetForExportAsync(new(" delete ", " user ", 10, now.AddMinutes(-1), now.AddMinutes(1), 0));
        Assert.Equal(1, Assert.Single(export).AuditLogId);
        Assert.Equal(2, (await repo.GetForExportAsync(new(MaxRecords: 20000))).Count);
        Assert.NotNull(await repo.GetByIdWithActorAsync(1)); Assert.Null(await repo.GetByIdWithActorAsync(999));
    }

    [Fact]
    public async Task Student_ticket_details_exclude_internal_deleted_messages_and_other_owners()
    {
        await using var db = Open();
        var repo = new SupportTicketRepository(db);
        var now = DateTime.UtcNow;
        await repo.AddAsync(new SupportTicket { SupportTicketId = 1, SubmitterUserId = 10, HandlerGovernanceAccountId = 5, TicketNumber = "T-001", Subject = "Subject", Description = "Description", Category = "ACADEMIC", Status = "OPEN", Priority = "HIGH", CreatedAt = now });
        await repo.AddAsync(new SupportTicket { SupportTicketId = 2, SubmitterUserId = 10, TicketNumber = "T-002", Subject = "Second", Description = "Description", Category = "OTHER", Status = "CLOSED", Priority = "NORMAL", CreatedAt = now.AddHours(-1) });
        foreach (var message in new[] {
            new SupportTicketMessage { SupportTicketMessageId = 1, SupportTicketId = 1, SenderId = 10, Body = "public", SentAt = now },
            new SupportTicketMessage { SupportTicketMessageId = 2, SupportTicketId = 1, SenderId = 5, Body = "internal", IsInternalNote = true, SentAt = now },
            new SupportTicketMessage { SupportTicketMessageId = 3, SupportTicketId = 1, SenderId = 10, Body = "deleted", DeletedAt = now, SentAt = now },
            new SupportTicketMessage { SupportTicketMessageId = 4, SupportTicketId = 1, SenderId = 10, Body = "old", SentAt = now.AddDays(-1) } }) await repo.AddMessageAsync(message);
        await repo.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var detail = await repo.GetByIdWithDetailsForStudentAsync(1, 10);
        Assert.NotNull(detail); Assert.Equal(new long[] { 4, 1 }, detail.Messages.Select(x => x.SupportTicketMessageId));
        Assert.Null(await repo.GetByIdWithDetailsForStudentAsync(1, 99));
        Assert.True(await repo.HasDuplicateRecentReplyAsync(1, 10, " public ", TimeSpan.FromMinutes(5)));
        Assert.False(await repo.HasDuplicateRecentReplyAsync(1, 10, "deleted", TimeSpan.FromMinutes(5)));
        Assert.False(await repo.HasDuplicateRecentReplyAsync(1, 10, "old", TimeSpan.FromMinutes(5)));
        Assert.False(await repo.HasDuplicateRecentReplyAsync(1, 99, "public", TimeSpan.FromMinutes(5)));
        Assert.Equal(1, await repo.CountActiveBySubmitterIdAsync(10));
        Assert.Equal(now, await repo.GetLatestTicketCreationTimeAsync(10)); Assert.Null(await repo.GetLatestTicketCreationTimeAsync(99));
        Assert.True(await repo.ExistsByTicketNumberAsync("T-001")); Assert.False(await repo.ExistsByTicketNumberAsync("missing"));
        var filtered = await repo.GetPagedAsync(" open ", " high ", " academic ", 10, 5, 1, 20);
        Assert.Equal(1, filtered.TotalCount); Assert.Single(filtered.Items);
    }

    [Fact]
    public async Task Reports_return_detail_when_content_preview_database_is_unavailable()
    {
        await using var db = Open();
        db.ContentReports.Add(new ContentReport { ContentReportId = 1, ReporterUserId = 10, TargetId = 1, TargetType = "ARTICLE", ReasonCode = "SPAM" });
        await db.SaveChangesAsync();
        var detail = await new ContentReportRepository(db).GetDetailByIdAsync(1);
        Assert.NotNull(detail); Assert.Null(detail.ReportedContent); Assert.Empty(detail.Actions);
    }
}
