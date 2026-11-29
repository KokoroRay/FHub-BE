using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Governance.Application.DTOs.Moderation;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;

namespace Governance.Application.Features.Commands.Moderation;

// Lệnh khóa hoặc mở khóa bình luận của một cuộc thảo luận.
public sealed record LockUnlockDiscussionCommand(
    long DiscussionId,
    bool IsLocked,
    long PerformedByStaffId,
    string? Reason = null
) : IRequest<ModerationActionResponseDto>;

// Lệnh ẩn hoặc hiện lại một nội dung cộng đồng.
public sealed record HideUnhideContentCommand(
    string TargetType,
    long TargetId,
    bool IsHidden,
    long PerformedByStaffId,
    string? Reason = null
) : IRequest<ModerationActionResponseDto>;

// Lệnh ghim hoặc bỏ ghim một cuộc thảo luận trong cộng đồng/môn học.
public sealed record PinUnpinDiscussionCommand(
    long DiscussionId,
    bool IsPinned,
    long PerformedByStaffId,
    string? Reason = null,
    long? CourseNodeId = null
) : IRequest<ModerationActionResponseDto>;

// Lệnh phát cảnh báo vi phạm tới một người dùng cụ thể.
public sealed record IssueWarningToUserCommand(
    long TargetUserId,
    long PerformedByStaffId,
    string Reason,
    DateTime? ExpiresAt = null
) : IRequest<ModerationActionResponseDto>;

// Handler tổng hợp xử lý các lệnh kiểm duyệt cộng đồng (khóa, ẩn, ghim, phát cảnh báo).
public sealed class ModerationCommandHandlers :
    IRequestHandler<LockUnlockDiscussionCommand, ModerationActionResponseDto>,
    IRequestHandler<HideUnhideContentCommand, ModerationActionResponseDto>,
    IRequestHandler<PinUnpinDiscussionCommand, ModerationActionResponseDto>,
    IRequestHandler<IssueWarningToUserCommand, ModerationActionResponseDto>
{
    private readonly ICommunityModerationRepository _moderationRepo;
    private readonly IGovernanceAccountRepository _accountRepo;

    public ModerationCommandHandlers(
        ICommunityModerationRepository moderationRepo,
        IGovernanceAccountRepository accountRepo)
    {
        _moderationRepo = moderationRepo;
        _accountRepo = accountRepo;
    }

    // Đảm bảo nhân sự kiểm duyệt có bản ghi GovernanceAccount tương ứng (tạo mới nếu chưa có).
    private async Task<long> EnsureReviewerAccountIdAsync(long staffId, CancellationToken ct)
    {
        var account = await _accountRepo.GetByStaffIdAsync(staffId, ct);
        if (account is null)
        {
            account = new GovernanceAccount
            {
                StaffId = staffId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            await _accountRepo.AddAsync(account, ct);
            await _accountRepo.SaveChangesAsync(ct);
        }
        return account.GovernanceAccountId;
    }

    // Xử lý khóa/mở khóa thảo luận và trả kết quả thao tác kiểm duyệt.
    public async Task<ModerationActionResponseDto> Handle(LockUnlockDiscussionCommand request, CancellationToken ct)
    {
        var reviewerAccountId = await EnsureReviewerAccountIdAsync(request.PerformedByStaffId, ct);
        var success = await _moderationRepo.LockUnlockDiscussionAsync(
            request.DiscussionId,
            request.IsLocked,
            reviewerAccountId,
            request.Reason,
            ct);

        if (!success)
        {
            throw new NotFoundException("Discussion/Question", request.DiscussionId);
        }

        var actionType = request.IsLocked ? "LOCK_DISCUSSION" : "UNLOCK_DISCUSSION";
        return new ModerationActionResponseDto(
            Success: true,
            Message: $"Request accepted: discussion {request.DiscussionId} will be {(request.IsLocked ? "locked" : "unlocked")}.",
            TargetId: request.DiscussionId,
            TargetType: "DISCUSSION",
            ActionType: actionType,
            Timestamp: DateTime.UtcNow
        );
    }

    // Xử lý ẩn/hiện nội dung và trả kết quả thao tác kiểm duyệt.
    public async Task<ModerationActionResponseDto> Handle(HideUnhideContentCommand request, CancellationToken ct)
    {
        var reviewerAccountId = await EnsureReviewerAccountIdAsync(request.PerformedByStaffId, ct);
        var success = await _moderationRepo.HideUnhideContentAsync(
            request.TargetType,
            request.TargetId,
            request.IsHidden,
            reviewerAccountId,
            request.Reason,
            ct);

        if (!success)
        {
            throw new NotFoundException(request.TargetType, request.TargetId);
        }

        var actionType = request.IsHidden ? "HIDE_CONTENT" : "UNHIDE_CONTENT";
        return new ModerationActionResponseDto(
            Success: true,
            Message: $"Request accepted: content {request.TargetType} #{request.TargetId} will be {(request.IsHidden ? "hidden" : "unhidden")}.",
            TargetId: request.TargetId,
            TargetType: request.TargetType.ToUpperInvariant(),
            ActionType: actionType,
            Timestamp: DateTime.UtcNow
        );
    }

    // Xử lý ghim/bỏ ghim thảo luận và trả kết quả thao tác kiểm duyệt.
    public async Task<ModerationActionResponseDto> Handle(PinUnpinDiscussionCommand request, CancellationToken ct)
    {
        var reviewerAccountId = await EnsureReviewerAccountIdAsync(request.PerformedByStaffId, ct);
        var success = await _moderationRepo.PinUnpinDiscussionAsync(
            request.DiscussionId,
            request.IsPinned,
            reviewerAccountId,
            request.Reason,
            request.CourseNodeId,
            ct);

        if (!success)
        {
            throw new NotFoundException("Discussion/Question", request.DiscussionId);
        }

        var actionType = request.IsPinned ? "PIN_CONTENT" : "UNPIN_CONTENT";
        var nodeSuffix = request.CourseNodeId.HasValue ? $" to course node {request.CourseNodeId.Value}" : string.Empty;
        return new ModerationActionResponseDto(
            Success: true,
            Message: $"Request accepted: discussion {request.DiscussionId} will be {(request.IsPinned ? "pinned" : "unpinned")}{nodeSuffix}.",
            TargetId: request.DiscussionId,
            TargetType: "DISCUSSION",
            ActionType: actionType,
            Timestamp: DateTime.UtcNow
        );
    }

    // Kiểm tra hợp lệ và gửi cảnh báo vi phạm tới người dùng mục tiêu.
    public async Task<ModerationActionResponseDto> Handle(IssueWarningToUserCommand request, CancellationToken ct)
    {
        if (request.TargetUserId <= 0)
        {
            throw new GovernanceException("VALIDATION_ERROR: A valid target user ID is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new GovernanceException("VALIDATION_ERROR: A warning reason is mandatory.");
        }

        var reviewerAccountId = await EnsureReviewerAccountIdAsync(request.PerformedByStaffId, ct);
        return await _moderationRepo.IssueWarningAsync(
            request.TargetUserId,
            request.Reason.Trim(),
            request.ExpiresAt,
            reviewerAccountId,
            ct);
    }
}
