using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace Governance.Domain.Entities;

// Thực thể lưu trữ báo cáo vi phạm nội dung do người dùng gửi lên
public class ContentReport
{
    public long ContentReportId { get; set; }
    public long ReporterUserId { get; set; }
    public long? ReviewerGovernanceAccountId { get; set; }
    public string TargetType { get; set; } = string.Empty;
    public long TargetId { get; set; }
    public string ReasonCode { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? EvidenceUrl { get; set; }
    public string Status { get; set; } = "PENDING";
    public string? ResolutionNote { get; set; }
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }

    // Bí danh tương thích ngược cho ReporterUserId (không ánh xạ DB)
    [NotMapped]
    public long ReporterAccountId
    {
        get => ReporterUserId;
        set => ReporterUserId = value;
    }

    // Bí danh tương thích ngược cho ReviewerGovernanceAccountId (không ánh xạ DB)
    [NotMapped]
    public long? ReviewerAccountId
    {
        get => ReviewerGovernanceAccountId;
        set => ReviewerGovernanceAccountId = value;
    }

    public GovernanceAccount? ReviewerAccount { get; set; }
    public ICollection<GovernanceAction> GovernanceActions { get; set; } = new List<GovernanceAction>();
}
