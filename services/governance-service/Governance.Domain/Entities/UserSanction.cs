using System;

namespace Governance.Domain.Entities;

public class UserSanction
{
    public int UserSanctionId { get; set; }
    public int UserId { get; set; }
    public int StaffId { get; set; }
    public string SanctionType { get; set; } = string.Empty; // Mute, Suspend, Warn
    public string Reason { get; set; } = string.Empty;
    public int? DurationDays { get; set; } // null means permanent
    public DateTime StartDate { get; set; } = DateTime.UtcNow;
    public DateTime? EndDate { get; set; } // null means permanent
    public bool IsActive { get; set; } = true;
    public int? ReportId { get; set; }
    
    // Revocation info (if unmuted/unsuspended before expiry)
    public DateTime? RevokedAt { get; set; }
    public int? RevokedByStaffId { get; set; }
    public string? RevokeReason { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual Report? Report { get; set; }
}
