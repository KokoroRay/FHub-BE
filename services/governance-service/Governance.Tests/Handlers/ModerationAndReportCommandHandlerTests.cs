using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using Xunit;
using Governance.Application.DTOs.Moderation;
using Governance.Application.DTOs.Reports;
using Governance.Application.Features.Commands.Moderation;
using Governance.Application.Features.Commands.Reports;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;

namespace Governance.Tests.Handlers;

public class ModerationAndReportCommandHandlerTests
{
    private readonly Mock<IContentReportRepository> _reportRepoMock = new();
    private readonly Mock<IGovernanceAccountRepository> _accountRepoMock = new();
    private readonly Mock<IAuditLogRepository> _auditRepoMock = new();
    private readonly Mock<ICommunityModerationRepository> _moderationRepoMock = new();

    [Fact]
    public async Task ProcessContentReport_ValidRequest_UpdatesReportAndAddsAudit()
    {
        // Arrange
        var report = new ContentReport
        {
            ContentReportId = 1,
            ReporterUserId = 10,
            TargetType = "QUESTION",
            TargetId = 100,
            ReasonCode = "SPAM",
            Status = "PENDING"
        };

        var reviewer = new GovernanceAccount
        {
            GovernanceAccountId = 5,
            StaffId = 2,
            IsActive = true
        };

        _reportRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(report);
        _accountRepoMock.Setup(a => a.GetByStaffIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reviewer);

        var handler = new ProcessContentReportCommandHandler(
            _reportRepoMock.Object,
            _accountRepoMock.Object,
            _auditRepoMock.Object);

        var command = new ProcessContentReportCommand(
            ReportId: 1,
            PerformedByStaffId: 2,
            Status: "RESOLVED",
            ResolutionNote: "Content reviewed and handled.",
            ActionType: "HIDE_CONTENT",
            ActionReason: "Violated community standards"
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal("RESOLVED", result.Status);
        Assert.Equal("Content reviewed and handled.", result.ResolutionNote);
        Assert.Equal(5, result.ReviewerAccountId);
        _reportRepoMock.Verify(r => r.UpdateAsync(report, It.IsAny<CancellationToken>()), Times.Once);
        _reportRepoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _auditRepoMock.Verify(a => a.AddAsync(It.Is<AuditLog>(l => l.ActionType == "PROCESS_REPORT"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LockDiscussion_ValidId_CallsRepoAndReturnsSuccess()
    {
        // Arrange
        var reviewer = new GovernanceAccount { GovernanceAccountId = 3, StaffId = 2 };
        _accountRepoMock.Setup(a => a.GetByStaffIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reviewer);
        _moderationRepoMock.Setup(m => m.LockUnlockDiscussionAsync(100, true, 3, "Spamming", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new LockUnlockDiscussionCommand(100, true, 2, "Spamming");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.Equal("LOCK_DISCUSSION", result.ActionType);
        Assert.Equal(100, result.TargetId);
    }

    [Fact]
    public async Task HideContent_ValidId_CallsRepoAndReturnsSuccess()
    {
        // Arrange
        var reviewer = new GovernanceAccount { GovernanceAccountId = 3, StaffId = 2 };
        _accountRepoMock.Setup(a => a.GetByStaffIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reviewer);
        _moderationRepoMock.Setup(m => m.HideUnhideContentAsync("QUESTION", 50, true, 3, "Inappropriate", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new HideUnhideContentCommand("QUESTION", 50, true, 2, "Inappropriate");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.Equal("HIDE_CONTENT", result.ActionType);
        Assert.Equal(50, result.TargetId);
    }

    [Fact]
    public async Task PinDiscussion_ValidId_CallsRepoAndReturnsSuccess()
    {
        // Arrange
        var reviewer = new GovernanceAccount { GovernanceAccountId = 3, StaffId = 2 };
        _accountRepoMock.Setup(a => a.GetByStaffIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reviewer);
        _moderationRepoMock.Setup(m => m.PinUnpinDiscussionAsync(20, true, 3, "Featured", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new PinUnpinDiscussionCommand(20, true, 2, "Featured");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.Equal("PIN_CONTENT", result.ActionType);
        Assert.Equal(20, result.TargetId);
    }

    [Fact]
    public async Task IssueWarning_ValidUser_ReturnsSuccess()
    {
        // Arrange
        var reviewer = new GovernanceAccount { GovernanceAccountId = 3, StaffId = 2 };
        _accountRepoMock.Setup(a => a.GetByStaffIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reviewer);

        var expectedResponse = new ModerationActionResponseDto(
            Success: true,
            Message: "Warning successfully issued to user ID 99.",
            TargetId: 99,
            TargetType: "USER",
            ActionType: "WARN",
            Timestamp: DateTime.UtcNow
        );

        _moderationRepoMock.Setup(m => m.IssueWarningAsync(99, "First warning for spam", null, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new IssueWarningToUserCommand(99, 2, "First warning for spam");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.Equal("WARN", result.ActionType);
        Assert.Equal(99, result.TargetId);
    }
}
