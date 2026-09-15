using System;

namespace Governance.Domain.Entities;

public class SystemAlert
{
    public int SystemAlertId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Severity { get; set; } = "Info"; // Info, Warning, Critical, Maintenance
    public string BannerColor { get; set; } = "Yellow"; // Yellow, Red, Blue, Orange
    public string TargetAudience { get; set; } = "All"; // All, Students, Staff
    public bool IsActive { get; set; } = true;
    public DateTime StartTime { get; set; } = DateTime.UtcNow;
    public DateTime? EndTime { get; set; }
    public int CreatedByStaffId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
