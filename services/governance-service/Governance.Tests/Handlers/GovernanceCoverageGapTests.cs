using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using FluentAssertions;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.SupportTickets;
using Governance.Application.Features.Commands.Reports;
using Governance.Application.Features.Commands.SupportTickets;
using Governance.Application.Features.Queries.Dashboard;
using Governance.Application.Interfaces;
using Governance.Application.Validators.SupportTickets;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using Moq;
using Xunit;

namespace Governance.Tests.Handlers;

public sealed class GovernanceCoverageGapTests
{
    // ─── CreateContentReportCommandHandler ───────────────────────────────────

    [Theory]
    [InlineData("question", 10, "spam", "  Offensive post  ", " https://fhub.com.vn/ev ")]
    [InlineData("ARTICLE", 22, "harassment", "   ", null)]
    [InlineData("WORKFLOW", 33, "misinformation", null, "   ")]
    [InlineData("STUDY_MATERIAL", 44, "copyright", "Desc", "https://example.com")]
    [InlineData("OTHER", 55, "other", null, null)]
    public async Task CreateContentReport_ValidInputs_SavesPendingReportAndReturnsDto(
        string targetType, long targetId, string reasonCode, string? desc, string? evidenceUrl)
    {
        var repo = new Mock<IContentReportRepository>();
        ContentReport? added = null;
        repo.Setup(r => r.AddAsync(It.IsAny<ContentReport>(), It.IsAny<CancellationToken>()))
            .Callback<ContentReport, CancellationToken>((cr, _) =>
            {
                cr.ContentReportId = 101;
                added = cr;
            })
            .Returns(Task.CompletedTask);
        repo.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var handler = new CreateContentReportCommandHandler(repo.Object);
        var result = await handler.Handle(
            new CreateContentReportCommand(7, targetType, targetId, reasonCode, desc, evidenceUrl),
            CancellationToken.None);

        result.ContentReportId.Should().Be(101);
        result.ReporterUserId.Should().Be(7);
        result.TargetType.Should().Be(targetType.Trim().ToUpperInvariant());
        result.TargetId.Should().Be(targetId);
        result.ReasonCode.Should().Be(reasonCode.Trim().ToUpperInvariant());
        result.Status.Should().Be("PENDING");
        added.Should().NotBeNull();
        added!.Description.Should().Be(string.IsNullOrWhiteSpace(desc) ? null : desc.Trim());
        added.EvidenceUrl.Should().Be(string.IsNullOrWhiteSpace(evidenceUrl) ? null : evidenceUrl.Trim());
        repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateContentReport_AllFieldsInvalid_ThrowsGovernanceValidationExceptionWithAllErrors()
    {
        var repo = new Mock<IContentReportRepository>();
        var handler = new CreateContentReportCommandHandler(repo.Object);

        var cmd = new CreateContentReportCommand(
            ReporterUserId: 7,
            TargetType: "INVALID_TYPE",
            TargetId: 0,
            ReasonCode: "   ",
            Description: new string('x', 2001));

        var ex = await Assert.ThrowsAsync<GovernanceValidationException>(() => handler.Handle(cmd, CancellationToken.None));
        ex.Errors.Should().ContainKeys("TargetType", "TargetId", "ReasonCode", "Description");
    }

    [Fact]
    public async Task CreateContentReport_NullTargetTypeAndTooLongReasonCode_ThrowsValidation()
    {
        var repo = new Mock<IContentReportRepository>();
        var handler = new CreateContentReportCommandHandler(repo.Object);

        var cmd = new CreateContentReportCommand(
            ReporterUserId: 7,
            TargetType: null!,
            TargetId: -5,
            ReasonCode: new string('R', 101),
            Description: "Short valid desc");

        var ex = await Assert.ThrowsAsync<GovernanceValidationException>(() => handler.Handle(cmd, CancellationToken.None));
        ex.Errors.Should().ContainKeys("TargetType", "TargetId", "ReasonCode");
        ex.Errors.Should().NotContainKey("Description");
    }

    [Fact]
    public async Task CreateContentReport_NullReasonCode_ThrowsValidation()
    {
        var repo = new Mock<IContentReportRepository>();
        var handler = new CreateContentReportCommandHandler(repo.Object);

        var cmd = new CreateContentReportCommand(7, "QUESTION", 1, null!);
        var ex = await Assert.ThrowsAsync<GovernanceValidationException>(() => handler.Handle(cmd, CancellationToken.None));
        ex.Errors.Should().ContainKey("ReasonCode");
    }

    // ─── AssignSupportTicketCommandHandler ───────────────────────────────────

    [Fact]
    public async Task AssignSupportTicket_NotFound_ThrowsNotFoundException()
    {
        var repo = new Mock<ISupportTicketRepository>();
        var mapper = new Mock<IMapper>();
        repo.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((SupportTicket?)null);

        var handler = new AssignSupportTicketCommandHandler(repo.Object, mapper.Object);
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new AssignSupportTicketCommand { SupportTicketId = 99, HandlerAccountId = 5 }, CancellationToken.None));
    }

    [Theory]
    [InlineData("OPEN", "IN_PROGRESS")]
    [InlineData("PENDING", "IN_PROGRESS")]
    [InlineData("WAITING", "IN_PROGRESS")]
    [InlineData("IN_PROGRESS", "IN_PROGRESS")]
    [InlineData("RESOLVED", "RESOLVED")]
    public async Task AssignSupportTicket_TransitionsExpectedStatuses(string initialStatus, string expectedStatus)
    {
        var ticket = new SupportTicket
        {
            SupportTicketId = 12,
            Status = initialStatus,
            ResolvedAt = DateTime.UtcNow.AddHours(-1),
            ClosedAt = DateTime.UtcNow.AddHours(-1),
        };
        var repo = new Mock<ISupportTicketRepository>();
        repo.Setup(r => r.GetByIdAsync(12, It.IsAny<CancellationToken>())).ReturnsAsync(ticket);
        repo.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<SupportTicketDto>(ticket))
            .Returns(new SupportTicketDto { SupportTicketId = 12, Status = expectedStatus, HandlerAccountId = 8 });

        var handler = new AssignSupportTicketCommandHandler(repo.Object, mapper.Object);
        var dto = await handler.Handle(new AssignSupportTicketCommand { SupportTicketId = 12, HandlerAccountId = 8 }, CancellationToken.None);

        ticket.HandlerAccountId.Should().Be(8);
        ticket.Status.Should().Be(expectedStatus);
        dto.Status.Should().Be(expectedStatus);
        if (initialStatus is "OPEN" or "PENDING" or "WAITING")
        {
            ticket.ResolvedAt.Should().BeNull();
            ticket.ClosedAt.Should().BeNull();
        }
        else
        {
            ticket.ResolvedAt.Should().NotBeNull();
        }
    }

    // ─── SupportTicketTextRules (Branch Coverage) ────────────────────────────

    [Fact]
    public void SupportTicketTextRules_CoversAllNormalizationAndValidationBranches()
    {
        SupportTicketTextRules.NormalizeSingleLine(null).Should().BeEmpty();
        SupportTicketTextRules.NormalizeSingleLine("   ").Should().BeEmpty();
        SupportTicketTextRules.NormalizeSingleLine("  hello   world \t ").Should().Be("hello world");

        SupportTicketTextRules.NormalizeCode(null).Should().BeEmpty();
        SupportTicketTextRules.NormalizeCode(" open ").Should().Be("OPEN");

        SupportTicketTextRules.NotContainHtmlOrScript(null).Should().BeTrue();
        SupportTicketTextRules.NotContainHtmlOrScript("Plain text").Should().BeTrue();
        SupportTicketTextRules.NotContainHtmlOrScript("<script>alert(1)</script>").Should().BeFalse();
        SupportTicketTextRules.NotContainHtmlOrScript("javascript:alert(1)").Should().BeFalse();
        SupportTicketTextRules.NotContainHtmlOrScript("data:text/html,hi").Should().BeFalse();

        SupportTicketTextRules.NotContainControlCharacters(null, false).Should().BeTrue();
        SupportTicketTextRules.NotContainControlCharacters("a\nb\rc\td", true).Should().BeTrue();
        SupportTicketTextRules.NotContainControlCharacters("a\nb", false).Should().BeFalse();
        SupportTicketTextRules.NotContainControlCharacters("a\0b", true).Should().BeFalse();

        SupportTicketTextRules.NotContainInvisibleOrInvalidCharacters(null).Should().BeTrue();
        SupportTicketTextRules.NotContainInvisibleOrInvalidCharacters("Hello 😀").Should().BeTrue(); // valid surrogate pair
        SupportTicketTextRules.NotContainInvisibleOrInvalidCharacters("\uD83D").Should().BeFalse(); // lone high surrogate at end
        SupportTicketTextRules.NotContainInvisibleOrInvalidCharacters("\uD83Da").Should().BeFalse(); // high surrogate + non-low
        SupportTicketTextRules.NotContainInvisibleOrInvalidCharacters("\uDE00").Should().BeFalse(); // lone low surrogate
        SupportTicketTextRules.NotContainInvisibleOrInvalidCharacters("hi\u200Bthere", false).Should().BeFalse(); // zero-width space
        SupportTicketTextRules.NotContainInvisibleOrInvalidCharacters("hi\u200Bthere", true).Should().BeTrue();

        SupportTicketTextRules.ContainsOnlyAllowedPlainTextCharacters(null).Should().BeTrue();
        SupportTicketTextRules.ContainsOnlyAllowedPlainTextCharacters("Valid title 123 (ok)!").Should().BeTrue();
        SupportTicketTextRules.ContainsOnlyAllowedPlainTextCharacters("Bad <> $ %").Should().BeFalse();

        SupportTicketTextRules.NotContainDangerousSqlKeywords(null).Should().BeTrue();
        SupportTicketTextRules.NotContainDangerousSqlKeywords("Normal question").Should().BeTrue();
        SupportTicketTextRules.NotContainDangerousSqlKeywords("DROP TABLE users").Should().BeFalse();
        SupportTicketTextRules.NotContainDangerousSqlKeywords("' OR 1=1").Should().BeFalse();

        SupportTicketTextRules.HasMeaningfulContent(null).Should().BeFalse();
        SupportTicketTextRules.HasMeaningfulContent("!!!").Should().BeFalse();
        SupportTicketTextRules.HasMeaningfulContent("abc").Should().BeTrue();

        SupportTicketTextRules.BeValidHttpUrl(null).Should().BeTrue();
        SupportTicketTextRules.BeValidHttpUrl("   ").Should().BeTrue();
        SupportTicketTextRules.BeValidHttpUrl("https://fhub.com.vn/test").Should().BeTrue();
        SupportTicketTextRules.BeValidHttpUrl("http://fhub.com.vn/test").Should().BeTrue();
        SupportTicketTextRules.BeValidHttpUrl("https://fhub.com.vn/has space").Should().BeFalse();
        SupportTicketTextRules.BeValidHttpUrl("ftp://fhub.com.vn/file").Should().BeFalse();
        SupportTicketTextRules.BeValidHttpUrl("not-a-url").Should().BeFalse();

        SupportTicketTextRules.EscapeLikePattern(@"a\b%c_d").Should().Be(@"a\\b\%c\_d");
    }

    // ─── GetAdminDashboardStatsQueryHandler ──────────────────────────────────

    [Fact]
    public async Task GetAdminDashboardStats_PopulatedData_FormatsTimeAgoAndBuildsPendingTasks()
    {
        var accRepo = new Mock<IGovernanceAccountRepository>();
        accRepo.Setup(r => r.GetPagedAsync(null, null, 1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Array.Empty<GovernanceAccount>(), 42));

        var tickets = new List<SupportTicket>
        {
            new() { SupportTicketId = 1, Subject = "T1", Priority = "URGENT", CreatedAt = DateTime.UtcNow.AddSeconds(-10) },
            new() { SupportTicketId = 2, Subject = "T2", Priority = "HIGH", CreatedAt = DateTime.UtcNow.AddMinutes(-15) },
            new() { SupportTicketId = 3, Subject = "T3", Priority = "MEDIUM", CreatedAt = DateTime.UtcNow.AddHours(-5) },
            new() { SupportTicketId = 4, Subject = "T4", Priority = "LOW", CreatedAt = DateTime.UtcNow.AddDays(-3) },
        };
        var ticketRepo = new Mock<ISupportTicketRepository>();
        ticketRepo.Setup(r => r.GetPagedAsync(null, null, null, null, null, 1, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync((tickets, 10));
        ticketRepo.Setup(r => r.GetPagedAsync("OPEN", null, null, null, null, 1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Array.Empty<SupportTicket>(), 3));
        ticketRepo.Setup(r => r.GetPagedAsync("IN_PROGRESS", null, null, null, null, 1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Array.Empty<SupportTicket>(), 2));
        ticketRepo.Setup(r => r.GetPagedAsync("RESOLVED", null, null, null, null, 1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Array.Empty<SupportTicket>(), 4));
        ticketRepo.Setup(r => r.GetPagedAsync(null, "URGENT", null, null, null, 1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Array.Empty<SupportTicket>(), 1));
        ticketRepo.Setup(r => r.GetPagedAsync(null, "HIGH", null, null, null, 1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Array.Empty<SupportTicket>(), 2));

        var audits = new List<AuditLog>
        {
            new() { AuditLogId = 50, ActorAccountId = 2, ActionType = "WARN", EntityType = "USER", EntityId = 9, CreatedAt = DateTime.UtcNow }
        };
        var auditRepo = new Mock<IAuditLogRepository>();
        auditRepo.Setup(r => r.GetPagedAsync(It.IsAny<AuditLogFilterParameters>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((audits, 1));

        var handler = new GetAdminDashboardStatsQueryHandler(accRepo.Object, ticketRepo.Object, auditRepo.Object);
        var result = await handler.Handle(new GetAdminDashboardStatsQuery(null), CancellationToken.None);

        result.TopStats.TotalUsers.Should().Be(42);
        result.TopStats.UrgentTicketsCount.Should().Be(3);
        result.UserActivity.Timeframe.Should().Be("Today");
        result.TicketsQueue.WaitingCount.Should().Be(1);
        result.TicketsQueue.RecentTickets.Select(x => x.TimeAgo).Should().Equal("just now", "15m ago", "5h ago", "3d ago");
        result.RecentAuditLogs.Should().HaveCount(1);
        result.PendingTasks.Should().HaveCount(1);
    }
}
