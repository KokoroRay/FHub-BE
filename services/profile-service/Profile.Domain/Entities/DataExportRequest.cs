using System;

namespace Profile.Domain.Entities;

public class DataExportRequest
{
    public long DataExportRequestId { get; set; }
    public long ProfileId { get; set; }
    public string ExportFormat { get; set; } = "JSON";
    public string Status { get; set; } = "PENDING";
    public string? ExportFileUrl { get; set; }
    public string? FailureReason { get; set; }
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }

    public virtual UserProfile? Profile { get; set; }
}
