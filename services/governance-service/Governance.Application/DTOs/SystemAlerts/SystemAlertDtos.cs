using System;

namespace Governance.Application.DTOs.SystemAlerts;

public class CreateSystemAlertRequest
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Severity { get; set; } = "Info"; // Info, Warning, Critical, Maintenance
    public string BannerColor { get; set; } = "Yellow"; // Yellow, Red, Blue, Orange
    public string TargetAudience { get; set; } = "All"; // All, Students, Staff
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
}

public class SystemAlertDto
{
    public int SystemAlertId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string BannerColor { get; set; } = string.Empty;
    public string TargetAudience { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int CreatedByStaffId { get; set; }
    public DateTime CreatedAt { get; set; }
}
