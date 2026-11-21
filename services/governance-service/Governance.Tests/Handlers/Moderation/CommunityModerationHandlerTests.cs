using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using Xunit;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Moderation;
using Governance.Application.Features.Commands.Moderation;
using Governance.Application.Features.Queries.Moderation;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;

namespace Governance.Tests.Handlers.Moderation;

public class CommunityModerationHandlerTests
{
    private readonly Mock<ICommunityModerationRepository> _moderationRepoMock = new();
    private readonly Mock<IGovernanceAccountRepository> _accountRepoMock = new();

    public CommunityModerationHandlerTests()
    {
        // Default reviewer account
        var defaultAccount = new GovernanceAccount
        {
            GovernanceAccountId = 1,
            StaffId = 10,
            IsActive = true
        };

        _accountRepoMock.Setup(a => a.GetByStaffIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(defaultAccount);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 1. Lock/Unlock Discussion
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task LockDiscussion_ValidId_ReturnsAcceptedRequest()
    {
        _moderationRepoMock
            .Setup(r => r.LockUnlockDiscussionAsync(101, true, 1, "Off-topic discussion", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new LockUnlockDiscussionCommand(101, true, 10, "Off-topic discussion");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal("LOCK_DISCUSSION", result.ActionType);
        Assert.Equal(101, result.TargetId);
        Assert.Equal("Request accepted: discussion 101 will be locked.", result.Message);
        _moderationRepoMock.Verify(r => r.LockUnlockDiscussionAsync(101, true, 1, "Off-topic discussion", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UnlockDiscussion_ValidId_ReturnsAcceptedRequest()
    {
        _moderationRepoMock
            .Setup(r => r.LockUnlockDiscussionAsync(101, false, 1, "Re-opened discussion", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new LockUnlockDiscussionCommand(101, false, 10, "Re-opened discussion");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal("UNLOCK_DISCUSSION", result.ActionType);
        Assert.Equal(101, result.TargetId);
        Assert.Equal("Request accepted: discussion 101 will be unlocked.", result.Message);
        _moderationRepoMock.Verify(r => r.LockUnlockDiscussionAsync(101, false, 1, "Re-opened discussion", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LockDiscussion_NotFound_ThrowsNotFoundException()
    {
        _moderationRepoMock
            .Setup(r => r.LockUnlockDiscussionAsync(999, true, 1, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new LockUnlockDiscussionCommand(999, true, 10);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task LockDiscussion_AccountNotExists_AutoCreatesGovernanceAccount()
    {
        _accountRepoMock.Setup(a => a.GetByStaffIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((GovernanceAccount?)null);

        _accountRepoMock.Setup(a => a.AddAsync(It.IsAny<GovernanceAccount>(), It.IsAny<CancellationToken>()))
            .Callback<GovernanceAccount, CancellationToken>((acc, _) => acc.GovernanceAccountId = 77)
            .Returns(Task.CompletedTask);

        _moderationRepoMock
            .Setup(r => r.LockUnlockDiscussionAsync(105, true, 77, "Locking", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new LockUnlockDiscussionCommand(105, true, 99, "Locking");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.Success);
        _accountRepoMock.Verify(a => a.AddAsync(It.Is<GovernanceAccount>(g => g.StaffId == 99), It.IsAny<CancellationToken>()), Times.Once);
        _accountRepoMock.Verify(a => a.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 2. Hide/Unhide Content
    // ─────────────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("QUESTION", 201, true, "HIDE_CONTENT")]
    [InlineData("ARTICLE", 301, true, "HIDE_CONTENT")]
    [InlineData("ANSWER", 401, true, "HIDE_CONTENT")]
    [InlineData("COMMENT", 501, true, "HIDE_CONTENT")]
    [InlineData("QUESTION", 201, false, "UNHIDE_CONTENT")]
    public async Task HideUnhideContent_ValidContent_ExecutesSuccessfully(string type, long id, bool isHidden, string expectedAction)
    {
        _moderationRepoMock
            .Setup(r => r.HideUnhideContentAsync(type, id, isHidden, 1, "Policy check", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new HideUnhideContentCommand(type, id, isHidden, 10, "Policy check");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal(expectedAction, result.ActionType);
        Assert.Equal(id, result.TargetId);
        Assert.Equal(type, result.TargetType);
    }

    [Fact]
    public async Task HideContent_NotFound_ThrowsNotFoundException()
    {
        _moderationRepoMock
            .Setup(r => r.HideUnhideContentAsync("QUESTION", 999, true, 1, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new HideUnhideContentCommand("QUESTION", 999, true, 10);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 3. Pin/Unpin Discussion to Node
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task PinDiscussion_ValidWithoutNode_PinsSuccessfully()
    {
        _moderationRepoMock
            .Setup(r => r.PinUnpinDiscussionAsync(50, true, 1, "Pinned featured", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new PinUnpinDiscussionCommand(50, true, 10, "Pinned featured");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal("PIN_CONTENT", result.ActionType);
        Assert.Equal(50, result.TargetId);
    }

    [Fact]
    public async Task PinDiscussion_WithNodeId_PinsToNodeSuccessfully()
    {
        _moderationRepoMock
            .Setup(r => r.PinUnpinDiscussionAsync(50, true, 1, "Pin to Node", 8, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new PinUnpinDiscussionCommand(50, true, 10, "Pin to Node", CourseNodeId: 8);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal("PIN_CONTENT", result.ActionType);
        Assert.Contains("to course node 8", result.Message);
        _moderationRepoMock.Verify(r => r.PinUnpinDiscussionAsync(50, true, 1, "Pin to Node", 8, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UnpinDiscussion_ValidId_UnpinsSuccessfully()
    {
        _moderationRepoMock
            .Setup(r => r.PinUnpinDiscussionAsync(50, false, 1, "Unpinning", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new PinUnpinDiscussionCommand(50, false, 10, "Unpinning");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal("UNPIN_CONTENT", result.ActionType);
        Assert.Equal(50, result.TargetId);
    }

    [Fact]
    public async Task PinDiscussion_NotFound_ThrowsNotFoundException()
    {
        _moderationRepoMock
            .Setup(r => r.PinUnpinDiscussionAsync(999, true, 1, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new PinUnpinDiscussionCommand(999, true, 10);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 4. Issue Warning to User
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task IssueWarning_ValidRequest_IssuesSuccessfully()
    {
        var expectedDto = new ModerationActionResponseDto(
            Success: true,
            Message: "Warning successfully issued to user ID 42.",
            TargetId: 42,
            TargetType: "USER",
            ActionType: "WARN",
            Timestamp: DateTime.UtcNow
        );

        _moderationRepoMock
            .Setup(r => r.IssueWarningAsync(42, "Academic misconduct in discussion", null, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedDto);

        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new IssueWarningToUserCommand(42, 10, "Academic misconduct in discussion");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal("WARN", result.ActionType);
        Assert.Equal(42, result.TargetId);
    }

    [Fact]
    public async Task IssueWarning_InvalidUserId_ThrowsGovernanceException()
    {
        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new IssueWarningToUserCommand(0, 10, "Reason");

        await Assert.ThrowsAsync<GovernanceException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task IssueWarning_EmptyReason_ThrowsGovernanceException(string reason)
    {
        var handler = new ModerationCommandHandlers(_moderationRepoMock.Object, _accountRepoMock.Object);
        var command = new IssueWarningToUserCommand(42, 10, reason);

        await Assert.ThrowsAsync<GovernanceException>(() => handler.Handle(command, CancellationToken.None));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 5. GetCommunityContentListQueryHandler
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetContentList_ValidQuery_ReturnsPagedResult()
    {
        var pagedItems = new List<CommunityContentItemDto>
        {
            new CommunityContentItemDto(1, "QUESTION", "What is Dependency Injection?", "Body summary", 15, "Student A", 3, false, false, "OPEN", 0, DateTime.UtcNow, DateTime.UtcNow),
            new CommunityContentItemDto(2, "QUESTION", "Async Await best practices", "Body summary", 18, "Student B", 3, true, false, "OPEN", 1, DateTime.UtcNow, DateTime.UtcNow)
        };

        var expectedResult = new PagedResult<CommunityContentItemDto>
        {
            Items = pagedItems,
            TotalCount = 2,
            PageNumber = 1,
            PageSize = 20
        };

        _moderationRepoMock
            .Setup(r => r.GetContentListAsync("QUESTION", "OPEN", 3, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        var handler = new ModerationQueryHandlers(_moderationRepoMock.Object);
        var query = new GetCommunityContentListQuery("QUESTION", "OPEN", 3, null, 1, 20);

        var result = await handler.Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal("What is Dependency Injection?", result.Items[0].Title);
    }

    [Fact]
    public async Task GetContentList_InvalidPagination_NormalizesBounds()
    {
        _moderationRepoMock
            .Setup(r => r.GetContentListAsync(null, null, null, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<CommunityContentItemDto> { Items = new List<CommunityContentItemDto>(), TotalCount = 0, PageNumber = 1, PageSize = 20 });

        var handler = new ModerationQueryHandlers(_moderationRepoMock.Object);
        var query = new GetCommunityContentListQuery(PageNumber: -5, PageSize: 500);

        var result = await handler.Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        _moderationRepoMock.Verify(r => r.GetContentListAsync(null, null, null, null, 1, 20, It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 6. GetCommunityContentDetailQueryHandler
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetContentDetail_ExistingQuestion_ReturnsDetailWithReportsAndHistory()
    {
        var detail = new CommunityContentDetailDto(
            Id: 50,
            ContentType: "QUESTION",
            Title: "Detailed Question Title",
            Body: "Full question content body here...",
            AuthorUserId: 12,
            AuthorName: "Nguyen Van User",
            CourseNodeId: 4,
            IsPinned: false,
            AreCommentsLocked: false,
            Status: "OPEN",
            ViewCount: 150,
            CreatedAt: DateTime.UtcNow.AddDays(-2),
            UpdatedAt: DateTime.UtcNow,
            RelatedReports: new List<CommunityReportSummaryDto>
            {
                new CommunityReportSummaryDto(1, 30, "SPAM", "Spam link inside", "PENDING", DateTime.UtcNow.AddHours(-3))
            },
            ActionHistory: new List<CommunityActionSummaryDto>
            {
                new CommunityActionSummaryDto(10, "LOCK_DISCUSSION", "Temporary lock", 1, DateTime.UtcNow.AddHours(-1))
            }
        );

        _moderationRepoMock
            .Setup(r => r.GetContentDetailAsync("QUESTION", 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(detail);

        var handler = new ModerationQueryHandlers(_moderationRepoMock.Object);
        var query = new GetCommunityContentDetailQuery("QUESTION", 50);

        var result = await handler.Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(50, result.Id);
        Assert.Equal("QUESTION", result.ContentType);
        Assert.Single(result.RelatedReports);
        Assert.Single(result.ActionHistory);
    }

    [Fact]
    public async Task GetContentDetail_NotFound_ThrowsNotFoundException()
    {
        _moderationRepoMock
            .Setup(r => r.GetContentDetailAsync("ARTICLE", 999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CommunityContentDetailDto?)null);

        var handler = new ModerationQueryHandlers(_moderationRepoMock.Object);
        var query = new GetCommunityContentDetailQuery("ARTICLE", 999);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(query, CancellationToken.None));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetContentDetail_InvalidTargetId_ThrowsGovernanceException(long id)
    {
        var handler = new ModerationQueryHandlers(_moderationRepoMock.Object);
        var query = new GetCommunityContentDetailQuery("QUESTION", id);

        await Assert.ThrowsAsync<GovernanceException>(() => handler.Handle(query, CancellationToken.None));
    }
}
