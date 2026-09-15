using System;

namespace Governance.Domain.Entities;

public class Report
{
    public int ReportId { get; set; }
    public int? ModerationRecordId { get; set; }
    public int ReporterId { get; set; }
    public int TargetId { get; set; }
    public string TargetType { get; set; } = string.Empty;
    public string ReasonCategory { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string Status { get; set; } = "PENDING";
    public int? ReviewedById { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual ModerationRecord? ModerationRecord { get; set; }
}
