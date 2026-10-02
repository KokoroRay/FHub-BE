using System;

namespace Governance.Domain.Entities;

public class GovernanceAction
{
    public long GovernanceActionId { get; set; }
    public long? ContentReportId { get; set; }
    public long PerformedByAccountId { get; set; }
    public long? TargetAccountId { get; set; }
    public string TargetType { get; set; } = string.Empty;
    public long? TargetId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime StartsAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
    public DateTime? RevertedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ContentReport? ContentReport { get; set; }
    public GovernanceAccount PerformedByAccount { get; set; } = null!;
    public GovernanceAccount? TargetAccount { get; set; }
}
