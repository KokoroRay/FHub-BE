using System;
using FluentValidation.TestHelper;
using Governance.Application.Features.Commands.Moderation;
using Governance.Application.Features.Queries.Moderation;
using Governance.Application.Validators.Moderation;
using Xunit;

namespace Governance.Tests.Validators.Moderation;

public class ModerationValidatorsTests
{
    private readonly LockUnlockDiscussionCommandValidator _lockValidator = new();
    private readonly HideUnhideContentCommandValidator _hideValidator = new();
    private readonly PinUnpinDiscussionCommandValidator _pinValidator = new();
    private readonly IssueWarningToUserCommandValidator _warnValidator = new();
    private readonly GetCommunityContentListQueryValidator _listQueryValidator = new();
    private readonly GetCommunityContentDetailQueryValidator _detailQueryValidator = new();

    // ─────────────────────────────────────────────────────────────────────────
    // 1. LockUnlockDiscussionCommandValidator
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void LockUnlockDiscussion_ValidCommand_PassesValidation()
    {
        var command = new LockUnlockDiscussionCommand(10, true, 2, "Spam moderation");
        var result = _lockValidator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void LockUnlockDiscussion_InvalidDiscussionId_FailsValidation(long discussionId)
    {
        var command = new LockUnlockDiscussionCommand(discussionId, true, 2, "Reason");
        var result = _lockValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.DiscussionId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void LockUnlockDiscussion_InvalidPerformedByStaffId_FailsValidation(long staffId)
    {
        var command = new LockUnlockDiscussionCommand(10, true, staffId, "Reason");
        var result = _lockValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.PerformedByStaffId);
    }

    [Fact]
    public void LockUnlockDiscussion_ReasonExceedsMaxLength_FailsValidation()
    {
        var command = new LockUnlockDiscussionCommand(10, true, 2, new string('A', 1001));
        var result = _lockValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Reason);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 2. HideUnhideContentCommandValidator
    // ─────────────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("QUESTION")]
    [InlineData("DISCUSSION")]
    [InlineData("ARTICLE")]
    [InlineData("ANSWER")]
    [InlineData("COMMENT")]
    public void HideUnhideContent_ValidTargetTypes_PassesValidation(string targetType)
    {
        var command = new HideUnhideContentCommand(targetType, 50, true, 2, "Violation");
        var result = _hideValidator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("INVALID_TYPE")]
    [InlineData("USER")]
    public void HideUnhideContent_InvalidTargetType_FailsValidation(string targetType)
    {
        var command = new HideUnhideContentCommand(targetType, 50, true, 2, "Violation");
        var result = _hideValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.TargetType);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void HideUnhideContent_InvalidTargetId_FailsValidation(long targetId)
    {
        var command = new HideUnhideContentCommand("QUESTION", targetId, true, 2, "Violation");
        var result = _hideValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.TargetId);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 3. PinUnpinDiscussionCommandValidator
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void PinUnpinDiscussion_ValidWithoutNode_PassesValidation()
    {
        var command = new PinUnpinDiscussionCommand(20, true, 2, "Featured discussion");
        var result = _pinValidator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void PinUnpinDiscussion_ValidWithNode_PassesValidation()
    {
        var command = new PinUnpinDiscussionCommand(20, true, 2, "Featured", CourseNodeId: 5);
        var result = _pinValidator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void PinUnpinDiscussion_InvalidDiscussionId_FailsValidation(long id)
    {
        var command = new PinUnpinDiscussionCommand(id, true, 2);
        var result = _pinValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.DiscussionId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void PinUnpinDiscussion_InvalidCourseNodeId_FailsValidation(long nodeId)
    {
        var command = new PinUnpinDiscussionCommand(20, true, 2, CourseNodeId: nodeId);
        var result = _pinValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.CourseNodeId);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 4. IssueWarningToUserCommandValidator
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void IssueWarningToUser_ValidCommand_PassesValidation()
    {
        var command = new IssueWarningToUserCommand(99, 2, "First warning for academic misconduct", DateTime.UtcNow.AddDays(7));
        var result = _warnValidator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-99)]
    public void IssueWarningToUser_InvalidTargetUserId_FailsValidation(long userId)
    {
        var command = new IssueWarningToUserCommand(userId, 2, "Reason");
        var result = _warnValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.TargetUserId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ab")] // Too short (< 3)
    public void IssueWarningToUser_InvalidReason_FailsValidation(string reason)
    {
        var command = new IssueWarningToUserCommand(99, 2, reason);
        var result = _warnValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Reason);
    }

    [Fact]
    public void IssueWarningToUser_ExpiresAtInPast_FailsValidation()
    {
        var command = new IssueWarningToUserCommand(99, 2, "Valid warning reason", DateTime.UtcNow.AddMinutes(-10));
        var result = _warnValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.ExpiresAt);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 5. GetCommunityContentListQueryValidator
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void GetContentList_ValidQuery_PassesValidation()
    {
        var query = new GetCommunityContentListQuery("QUESTION", "OPEN", 5, "Algorithms", 1, 20);
        var result = _listQueryValidator.TestValidate(query);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GetContentList_InvalidPageNumber_FailsValidation(int pageNumber)
    {
        var query = new GetCommunityContentListQuery(PageNumber: pageNumber);
        var result = _listQueryValidator.TestValidate(query);
        result.ShouldHaveValidationErrorFor(x => x.PageNumber);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(101)]
    public void GetContentList_InvalidPageSize_FailsValidation(int pageSize)
    {
        var query = new GetCommunityContentListQuery(PageSize: pageSize);
        var result = _listQueryValidator.TestValidate(query);
        result.ShouldHaveValidationErrorFor(x => x.PageSize);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 6. GetCommunityContentDetailQueryValidator
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void GetContentDetail_ValidQuery_PassesValidation()
    {
        var query = new GetCommunityContentDetailQuery("QUESTION", 100);
        var result = _detailQueryValidator.TestValidate(query);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GetContentDetail_InvalidTargetId_FailsValidation(long targetId)
    {
        var query = new GetCommunityContentDetailQuery("QUESTION", targetId);
        var result = _detailQueryValidator.TestValidate(query);
        result.ShouldHaveValidationErrorFor(x => x.TargetId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GetContentDetail_EmptyTargetType_FailsValidation(string targetType)
    {
        var query = new GetCommunityContentDetailQuery(targetType, 100);
        var result = _detailQueryValidator.TestValidate(query);
        result.ShouldHaveValidationErrorFor(x => x.TargetType);
    }
}
