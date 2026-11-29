namespace Governance.Application.DTOs.AuditLogs;

// DTO tóm tắt bản ghi nhật ký kiểm toán dùng cho màn hình danh sách.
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
