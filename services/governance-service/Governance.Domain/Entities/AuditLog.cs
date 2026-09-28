using System;

namespace Governance.Domain.Entities;

public class AuditLog
{
    public long AuditLogId { get; set; }
    public long? ActorAccountId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public long? EntityId { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public GovernanceAccount? ActorAccount { get; set; }
}
