using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using Xunit;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Reports;
using Governance.Application.Features.Commands.Reports;
using Governance.Application.Features.Queries.Reports;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;

namespace Governance.Tests.Handlers.Reports;

public class ContentReportHandlerTests
{
    private readonly Mock<IContentReportRepository> _reportRepoMock = new();
    private readonly Mock<IGovernanceAccountRepository> _accountRepoMock = new();
    private readonly Mock<IAuditLogRepository> _auditRepoMock = new();

    [Fact]
    public async Task GetReports_WithFilters_ReturnsPagedResult()
    {
        // Arrange
        var items = new List<ContentReportDto>
        {
            new(
                ContentReportId: 1,
                ReporterUserId: 100,
                ReviewerGovernanceAccountId: null,
                TargetType: "QUESTION",
                TargetId: 50,
                ReasonCode: "SPAM",
                Description: "Spam content",
                EvidenceUrl: "https://example.com/img.png",
                Status: "PENDING",
                ResolutionNote: null,
                SubmittedAt: DateTime.UtcNow,
                ReviewedAt: null
            )
        };
        var pagedResult = PagedResult<ContentReportDto>.Create(items, 1, 1, 20);

        var query = new GetReportsQuery(
            UserId: 1,
            Status: "PENDING",
            TargetType: "QUESTION",
            ReasonCode: "SPAM",
            PageNumber: 1,
            PageSize: 20
        );

        _reportRepoMock.Setup(r => r.ListAsync(query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

        var handler = new ReportHandlers(_reportRepoMock.Object);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.TotalCount);
        Assert.Single(result.Items);
        Assert.Equal("SPAM", result.Items[0].ReasonCode);
        Assert.Equal("PENDING", result.Items[0].Status);
    }

    [Fact]
    public async Task GetReportDetail_ExistingId_ReturnsDetailWithPreview()
    {
        // Arrange
        var preview = new ReportedContentPreviewDto(
            TargetType: "QUESTION",
            TargetId: 50,
            AuthorUserId: 101,
            Title: "Offensive Question Title",
            Body: "Question body text",
            Status: "OPEN",
            IsDeleted: false,
            AreCommentsLocked: false,
            CreatedAt: DateTime.UtcNow.AddDays(-1)
        );

        var actions = new List<ReportGovernanceActionDto>
        {
            new(
                GovernanceActionId: 1,
                ActionType: "HIDE_CONTENT",
                Reason: "Report accepted",
                PerformedByGovernanceAccountId: 5,
                StartsAt: DateTime.UtcNow,
                ExpiresAt: null,
                CreatedAt: DateTime.UtcNow
            )
        };

        var expectedDetail = new ContentReportDetailDto(
            ContentReportId: 1,
            ReporterUserId: 100,
            ReviewerGovernanceAccountId: 5,
            TargetType: "QUESTION",
            TargetId: 50,
            ReasonCode: "HARASSMENT",
            Description: "Harassing user in question",
            EvidenceUrl: null,
            Status: "ACCEPTED",
            ResolutionNote: "Confirmed harassment, hidden from feed",
            SubmittedAt: DateTime.UtcNow.AddDays(-2),
            ReviewedAt: DateTime.UtcNow,
            ReportedContent: preview,
            Actions: actions
        );

        _reportRepoMock.Setup(r => r.GetDetailByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedDetail);

        var handler = new ReportHandlers(_reportRepoMock.Object);

        // Act
        var result = await handler.Handle(new GetReportQuery(UserId: 1, ReportId: 1), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.ContentReportId);
        Assert.Equal("ACCEPTED", result.Status);
        Assert.NotNull(result.ReportedContent);
        Assert.Equal("Offensive Question Title", result.ReportedContent.Title);
        Assert.Single(result.Actions);
    }

    [Fact]
    public async Task GetReportDetail_NonExistentId_ThrowsNotFoundException()
    {
        // Arrange
        _reportRepoMock.Setup(r => r.GetDetailByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ContentReportDetailDto?)null);

        var handler = new ReportHandlers(_reportRepoMock.Object);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetReportQuery(UserId: 1, ReportId: 999), CancellationToken.None));
    }

    [Fact]
    public async Task ProcessReport_AcceptAndHideContent_AppliesActionAndRecordsAudit()
    {
        // Arrange
        var report = new ContentReport
        {
            ContentReportId = 1,
            ReporterUserId = 10,
            TargetType = "QUESTION",
            TargetId = 50,
            ReasonCode = "SPAM",
            Status = "PENDING"
        };

        var reviewer = new GovernanceAccount
        {
            GovernanceAccountId = 7,
            StaffId = 3,
            IsActive = true
        };

        _reportRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(report);
        _accountRepoMock.Setup(a => a.GetByStaffIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reviewer);
        _reportRepoMock.Setup(r => r.ApplyContentModerationActionAsync("QUESTION", 50, "HIDE_CONTENT", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new ProcessContentReportCommandHandler(
            _reportRepoMock.Object,
            _accountRepoMock.Object,
            _auditRepoMock.Object);

        var command = new ProcessContentReportCommand(
            ReportId: 1,
            PerformedByStaffId: 3,
            Status: "ACCEPTED",
            ResolutionNote: "Spam content confirmed. Hidden from feed.",
            ActionType: "HIDE_CONTENT",
            ActionReason: "Violated FHUB terms",
            IpAddress: "127.0.0.1",
            UserAgent: "PostmanRuntime/7.39.0"
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal("ACCEPTED", result.Status);
        Assert.Equal("Spam content confirmed. Hidden from feed.", result.ResolutionNote);
        Assert.Equal(7, result.ReviewerGovernanceAccountId);
        Assert.NotNull(result.ReviewedAt);

        _reportRepoMock.Verify(r => r.ApplyContentModerationActionAsync("QUESTION", 50, "HIDE_CONTENT", It.IsAny<CancellationToken>()), Times.Once);
        _reportRepoMock.Verify(r => r.UpdateAsync(report, It.IsAny<CancellationToken>()), Times.Once);
        _reportRepoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

        _auditRepoMock.Verify(a => a.AddAsync(It.Is<AuditLog>(l =>
            l.GovernanceAccountId == 7 &&
            l.EntityType == "ContentReport" &&
            l.EntityId == 1 &&
            l.IpAddress == "127.0.0.1" &&
            l.UserAgent == "PostmanRuntime/7.39.0" &&
            l.ActionType == "PROCESS_REPORT"
        ), It.IsAny<CancellationToken>()), Times.Once);

        Assert.Single(report.GovernanceActions);
        var action = ((List<GovernanceAction>)report.GovernanceActions)[0];
        Assert.Equal("HIDE_CONTENT", action.ActionType);
        Assert.Equal(1, action.ContentReportId);
        Assert.Equal(7, action.PerformedByGovernanceAccountId);
    }

    [Fact]
    public async Task ProcessReport_ResolvedWithLockDiscussion_AppliesLockAction()
    {
        // Arrange
        var report = new ContentReport
        {
            ContentReportId = 2,
            ReporterUserId = 20,
            TargetType = "QUESTION",
            TargetId = 60,
            ReasonCode = "FLAME_WAR",
            Status = "PENDING"
        };

        var reviewer = new GovernanceAccount { GovernanceAccountId = 4, StaffId = 2 };

        _reportRepoMock.Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(report);
        _accountRepoMock.Setup(a => a.GetByStaffIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reviewer);
        _reportRepoMock.Setup(r => r.ApplyContentModerationActionAsync("QUESTION", 60, "LOCK_DISCUSSION", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new ProcessContentReportCommandHandler(
            _reportRepoMock.Object,
            _accountRepoMock.Object,
            _auditRepoMock.Object);

        var command = new ProcessContentReportCommand(
            ReportId: 2,
            PerformedByStaffId: 2,
            Status: "RESOLVED",
            ResolutionNote: "Discussions spiraled into flame war. Locked comments.",
            ActionType: "LOCK_DISCUSSION"
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal("RESOLVED", result.Status);
        _reportRepoMock.Verify(r => r.ApplyContentModerationActionAsync("QUESTION", 60, "LOCK_DISCUSSION", It.IsAny<CancellationToken>()), Times.Once);
        Assert.Single(report.GovernanceActions);
    }

    [Fact]
    public async Task ProcessReport_RejectReport_DoesNotApplyContentAction()
    {
        // Arrange
        var report = new ContentReport
        {
            ContentReportId = 3,
            ReporterUserId = 30,
            TargetType = "ARTICLE",
            TargetId = 70,
            ReasonCode = "INAPPROPRIATE",
            Status = "PENDING"
        };

        var reviewer = new GovernanceAccount { GovernanceAccountId = 5, StaffId = 2 };

        _reportRepoMock.Setup(r => r.GetByIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(report);
        _accountRepoMock.Setup(a => a.GetByStaffIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reviewer);

        var handler = new ProcessContentReportCommandHandler(
            _reportRepoMock.Object,
            _accountRepoMock.Object,
            _auditRepoMock.Object);

        var command = new ProcessContentReportCommand(
            ReportId: 3,
            PerformedByStaffId: 2,
            Status: "REJECTED",
            ResolutionNote: "Reviewed content: does not violate any community guidelines."
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal("REJECTED", result.Status);
        Assert.Empty(report.GovernanceActions);
        _reportRepoMock.Verify(r => r.ApplyContentModerationActionAsync(It.IsAny<string>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _auditRepoMock.Verify(a => a.AddAsync(It.IsAny<AuditLog>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessReport_EscalateToAdmin_RecordsEscalationAction()
    {
        // Arrange
        var report = new ContentReport
        {
            ContentReportId = 4,
            ReporterUserId = 40,
            TargetType = "ARTICLE",
            TargetId = 80,
            ReasonCode = "SEVERE_VIOLATION",
            Status = "PENDING"
        };

        var reviewer = new GovernanceAccount { GovernanceAccountId = 6, StaffId = 2 };

        _reportRepoMock.Setup(r => r.GetByIdAsync(4, It.IsAny<CancellationToken>()))
            .ReturnsAsync(report);
        _accountRepoMock.Setup(a => a.GetByStaffIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reviewer);

        var handler = new ProcessContentReportCommandHandler(
            _reportRepoMock.Object,
            _accountRepoMock.Object,
            _auditRepoMock.Object);

        var command = new ProcessContentReportCommand(
            ReportId: 4,
            PerformedByStaffId: 2,
            Status: "ESCALATED",
            ResolutionNote: "Severe legal/copyright issue, escalates to Senior Admin.",
            ActionType: "ESCALATE",
            ActionReason: "Needs legal team review"
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal("ESCALATED", result.Status);
        Assert.Single(report.GovernanceActions);
        Assert.Equal("ESCALATE", ((List<GovernanceAction>)report.GovernanceActions)[0].ActionType);
    }

    [Fact]
    public async Task ProcessReport_NonExistentReport_ThrowsNotFoundException()
    {
        // Arrange
        _reportRepoMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ContentReport?)null);

        var handler = new ProcessContentReportCommandHandler(
            _reportRepoMock.Object,
            _accountRepoMock.Object,
            _auditRepoMock.Object);

        var command = new ProcessContentReportCommand(
            ReportId: 999,
            PerformedByStaffId: 2,
            Status: "ACCEPTED",
            ResolutionNote: "Note"
        );

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task ProcessReport_EmptyResolutionNote_ThrowsGovernanceValidationException()
    {
        // Arrange
        var report = new ContentReport { ContentReportId = 5, Status = "PENDING" };
        _reportRepoMock.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(report);

        var handler = new ProcessContentReportCommandHandler(
            _reportRepoMock.Object,
            _accountRepoMock.Object,
            _auditRepoMock.Object);

        var command = new ProcessContentReportCommand(
            ReportId: 5,
            PerformedByStaffId: 2,
            Status: "ACCEPTED",
            ResolutionNote: "   "
        );

        // Act & Assert
        await Assert.ThrowsAsync<GovernanceValidationException>(() =>
            handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task ProcessReport_InvalidStatus_ThrowsGovernanceValidationException()
    {
        // Arrange
        var report = new ContentReport { ContentReportId = 6, Status = "PENDING" };
        _reportRepoMock.Setup(r => r.GetByIdAsync(6, It.IsAny<CancellationToken>()))
            .ReturnsAsync(report);

        var handler = new ProcessContentReportCommandHandler(
            _reportRepoMock.Object,
            _accountRepoMock.Object,
            _auditRepoMock.Object);

        var command = new ProcessContentReportCommand(
            ReportId: 6,
            PerformedByStaffId: 2,
            Status: "UNKNOWN_STATUS",
            ResolutionNote: "Note"
        );

        // Act & Assert
        await Assert.ThrowsAsync<GovernanceValidationException>(() =>
            handler.Handle(command, CancellationToken.None));
    }
}
