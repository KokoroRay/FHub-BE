using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace Governance.Domain.Entities;

// Thực thể ghi nhận biện pháp xử lý kỷ luật hoặc kiểm duyệt (WARN, MUTE, SUSPEND, HIDE, LOCK, PIN...)
public class GovernanceAction
{
    public long GovernanceActionId { get; set; }
    public long? ContentReportId { get; set; }
    public long PerformedByGovernanceAccountId { get; set; }
    public string TargetType { get; set; } = string.Empty;
    public long? TargetId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime StartsAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
    public DateTime? RevertedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Bí danh tương thích ngược cho PerformedByGovernanceAccountId (không ánh xạ DB)
    [NotMapped]
    public long PerformedByAccountId
    {
        get => PerformedByGovernanceAccountId;
        set => PerformedByGovernanceAccountId = value;
    }

    // Bí danh tương thích ngược cho TargetId (không ánh xạ DB)
    [NotMapped]
    public long? TargetAccountId
    {
        get => TargetId;
        set => TargetId = value;
    }

    public ContentReport? ContentReport { get; set; }
    public GovernanceAccount PerformedByAccount { get; set; } = null!;
}
