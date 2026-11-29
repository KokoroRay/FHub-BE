using System.Threading;
using System.Threading.Tasks;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Moderation;

namespace Governance.Application.Interfaces;

// Giao diện repository thực hiện kiểm duyệt nội dung cộng đồng và cảnh báo người dùng.
public interface ICommunityModerationRepository
{
    Task<bool> LockUnlockDiscussionAsync(long discussionId, bool isLocked, long reviewerAccountId, string? reason, CancellationToken ct = default);
    Task<bool> HideUnhideContentAsync(string targetType, long targetId, bool isHidden, long reviewerAccountId, string? reason, CancellationToken ct = default);
    Task<bool> PinUnpinDiscussionAsync(long discussionId, bool isPinned, long reviewerAccountId, string? reason, long? courseNodeId = null, CancellationToken ct = default);
    Task<ModerationActionResponseDto> IssueWarningAsync(long targetUserId, string reason, DateTime? expiresAt, long reviewerAccountId, CancellationToken ct = default);
    Task<PagedResult<CommunityContentItemDto>> GetContentListAsync(string? contentType, string? status, long? courseNodeId, string? searchTerm, int pageNumber, int pageSize, CancellationToken ct = default);
    Task<CommunityContentDetailDto?> GetContentDetailAsync(string targetType, long targetId, CancellationToken ct = default);
}
