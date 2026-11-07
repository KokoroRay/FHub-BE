using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Content.Application.DTOs.Moderation;

namespace Content.Application.Interfaces;

public interface IContentModerationService
{
    /// <summary>
    /// Executes the 2-stage moderation scan (Fast Heuristic -> DeepSeek AI).
    /// If auto-rejected, immediately puts content into Quarantine and notifies author.
    /// </summary>
    Task<ContentScanResult> ScanAndModerateAsync(ContentScanRequest request, CancellationToken ct = default);

    /// <summary>
    /// Submits a user appeal for a quarantined item within the 3-day window.
    /// </summary>
    Task<bool> SubmitAppealAsync(long userId, SubmitAppealRequest request, CancellationToken ct = default);

    /// <summary>
    /// Fetches all quarantined items owned by the specified user.
    /// </summary>
    Task<List<QuarantinedItemDto>> GetUserQuarantinedItemsAsync(long userId, CancellationToken ct = default);

    /// <summary>
    /// Fetches the moderation review queue for Staff/Moderators/Admins (PENDING_REVIEW and APPEAL_PENDING).
    /// </summary>
    Task<List<ModerationQueueItemDto>> GetModerationQueueAsync(string? statusFilter = null, CancellationToken ct = default);

    /// <summary>
    /// Operator (Moderator / Admin) approves or rejects a pending or appealed item.
    /// If rejected 3 times, item is permanently deleted.
    /// </summary>
    Task<bool> ProcessOperatorDecisionAsync(long staffId, OperatorDecisionRequest request, CancellationToken ct = default);

    /// <summary>
    /// Purges items whose 3-day appeal window has expired without successful appeal.
    /// </summary>
    Task<int> PurgeExpiredQuarantinedItemsAsync(CancellationToken ct = default);
}
