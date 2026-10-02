namespace Governance.Application.DTOs.AuditLogs;

/// <summary>
/// Summary DTO for audit log list views.
/// </summary>
public sealed class AuditLogDto
{
    public long AuditLogId { get; init; }
    public long? ActorAccountId { get; init; }
    public long? ActorUserId { get; init; }
    public string? ActorRole { get; init; }
    public string ActionType { get; init; } = string.Empty;
    public string EntityType { get; init; } = string.Empty;
    public long? EntityId { get; init; }
    public string? IpAddress { get; init; }
    public DateTime CreatedAt { get; init; }
}
