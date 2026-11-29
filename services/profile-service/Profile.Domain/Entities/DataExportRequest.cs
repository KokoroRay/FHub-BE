using System;

namespace Profile.Domain.Entities;

// Entity lưu yêu cầu xuất dữ liệu cá nhân (GDPR Takeout) của một hồ sơ
public class DataExportRequest
{
    public long DataExportRequestId { get; set; }
    public long ProfileId { get; set; }
    public string ExportFormat { get; set; } = "JSON";
    // Trạng thái xử lý: PENDING / COMPLETED / FAILED
    public string Status { get; set; } = "PENDING";
    public string? ExportFileUrl { get; set; }
    public string? FailureReason { get; set; }
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }

    public virtual UserProfile? Profile { get; set; }
}
