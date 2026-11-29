namespace Governance.Application.DTOs.GovernanceAccounts;

// DTO tóm tắt tài khoản quản trị dùng cho danh sách.
public sealed class GovernanceAccountDto
{
    public long GovernanceAccountId { get; init; }
    public long UserId { get; init; }
    public string GovernanceRole { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}

// Dữ liệu đầu vào khi cập nhật vai trò quản trị của tài khoản.
public sealed record UpdateGovernanceRoleRequest(
    string GovernanceRole
);
