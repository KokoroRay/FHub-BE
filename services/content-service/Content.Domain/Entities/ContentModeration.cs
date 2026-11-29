using System;

namespace Content.Domain.Entities;

// Thực thể bản ghi kiểm duyệt nội dung, theo dõi trạng thái tạm giữ, kháng cáo và quyết định xử lý
public class ContentModeration
{
    public long ContentModerationId { get; set; }
    // Loại đối tượng bị kiểm duyệt: ARTICLE | QUESTION | COMMENT | MEDIA
    public string TargetType { get; set; } = "ARTICLE";
    public long TargetId { get; set; }
    public long AuthorUserId { get; set; }
    public string TargetTitle { get; set; } = string.Empty;
    public string? TargetContentExcerpt { get; set; }

    // Trạng thái kiểm duyệt: APPROVED | PENDING_REVIEW | REJECTED_QUARANTINED | APPEAL_PENDING | DELETED_PERMANENT
    public string Status { get; set; } = "PENDING_REVIEW";
    // Mức độ nghiêm trọng: CLEAN | SUSPICIOUS | SEVERE
    public string Severity { get; set; } = "CLEAN";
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
    // Quyết định của người kiểm duyệt: APPROVED | REJECTED
    public string? ReviewerDecision { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
