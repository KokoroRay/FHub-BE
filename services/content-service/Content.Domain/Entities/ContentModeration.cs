using System;

namespace Content.Domain.Entities;

public class ContentModeration
{
    public long ContentModerationId { get; set; }
    public string TargetType { get; set; } = "ARTICLE"; // ARTICLE | QUESTION | COMMENT | MEDIA
    public long TargetId { get; set; }
    public long AuthorUserId { get; set; }
    public string TargetTitle { get; set; } = string.Empty;
    public string? TargetContentExcerpt { get; set; }

    public string Status { get; set; } = "PENDING_REVIEW"; // APPROVED | PENDING_REVIEW | REJECTED_QUARANTINED | APPEAL_PENDING | DELETED_PERMANENT
    public string Severity { get; set; } = "CLEAN"; // CLEAN | SUSPICIOUS | SEVERE
    public double Confidence { get; set; } = 0.0;
    public string? Categories { get; set; }
    public string? ViolationReason { get; set; }
    public string? FastScanMatch { get; set; }

    public int RejectCount { get; set; } = 0;
    public DateTime? QuarantinedAt { get; set; }
    public DateTime? CanAppealUntil { get; set; }

    public string? AppealReason { get; set; }
    public DateTime? AppealedAt { get; set; }

    public long? ReviewedByStaffId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewerNote { get; set; }
    public string? ReviewerDecision { get; set; } // APPROVED | REJECTED

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
