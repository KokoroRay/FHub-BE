namespace Governance.Application.DTOs.AuditLogs;

/// <summary>
/// Detailed DTO for audit log single-item inspection.
/// Includes full before/after snapshots and user agent details.
/// </summary>
public sealed class AuditLogDetailDto
{
    public long AuditLogId { get; init; }
    public long? ActorAccountId { get; init; }
    public long? ActorUserId { get; init; }
    public string? ActorRole { get; init; }
    public string ActionType { get; init; } = string.Empty;
    public string EntityType { get; init; } = string.Empty;
    public long? EntityId { get; init; }
    public string? OldValues { get; init; }
    public string? NewValues { get; init; }
    public string? IpAddress { get; init; }
    public string? UserAgent { get; init; }
    public DateTime CreatedAt { get; init; }
}
