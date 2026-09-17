using System;

namespace Governance.Domain.Events;

public class UserSanctionAppliedEvent
{
    public int UserSanctionId { get; set; }
    public int UserId { get; set; }
    public int StaffId { get; set; }
    public string SanctionType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}

public class UserSanctionRevokedEvent
{
    public int UserSanctionId { get; set; }
    public int UserId { get; set; }
    public int StaffId { get; set; }
    public string RevokeReason { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}

public class SystemAlertBroadcastedEvent
{
    public int SystemAlertId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string BannerColor { get; set; } = string.Empty;
    public string TargetAudience { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}

public class AccountVerificationProcessedEvent
{
    public int VerificationRequestId { get; set; }
    public int UserId { get; set; }
    public string TargetRole { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int StaffId { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}

public class AccountWipedEvent
{
    public int UserId { get; set; }
    public int AdminId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}
