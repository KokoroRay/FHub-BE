namespace Governance.Application.DTOs.GovernanceAccounts;

// Dữ liệu yêu cầu áp dụng hành động quản trị (SUSPEND, MUTE, WARN, v.v.).
public sealed class CreateGovernanceActionRequest
{
    // Loại hành động: SUSPEND | MUTE | WARN
    public string ActionType { get; init; } = string.Empty;

    // Lý do nghiệp vụ bắt buộc để lưu vết kiểm toán
    public string Reason { get; init; } = string.Empty;

    // Thời điểm hết hiệu lực (tùy chọn; null nghĩa là vĩnh viễn)
    public DateTime? ExpiresAt { get; init; }
}

// DTO phản hồi sau khi ghi nhận hành động quản trị.
public sealed class GovernanceActionDto
{
    public long GovernanceActionId { get; init; }
    public long TargetAccountId { get; init; }
    public string ActionType { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public DateTime StartsAt { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public DateTime CreatedAt { get; init; }
}

// Dữ liệu yêu cầu xóa sạch dữ liệu tài khoản (vô hiệu hóa vĩnh viễn kèm ghi nhật ký).
public sealed class WipeUserAccountRequest
{
    // Lý do nghiệp vụ bắt buộc cho thao tác xóa tài khoản
    public string Reason { get; init; } = string.Empty;
}
