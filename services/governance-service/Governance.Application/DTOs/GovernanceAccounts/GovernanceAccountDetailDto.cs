namespace Governance.Application.DTOs.GovernanceAccounts;

// DTO tóm tắt một hành động quản trị áp dụng lên tài khoản.
public sealed class GovernanceActionSummaryDto
{
    public long GovernanceActionId { get; init; }
    public string ActionType { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public long PerformedByAccountId { get; init; }
    public DateTime StartsAt { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public DateTime? RevertedAt { get; init; }
    public DateTime CreatedAt { get; init; }
}

// DTO tóm tắt yêu cầu xác minh thủ công gắn với tài khoản quản trị.
public sealed class VerificationRequestSummaryDto
{
    public long ManualVerificationRequestId { get; init; }
    public string VerificationType { get; init; } = string.Empty;
    public string? StudentCode { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime SubmittedAt { get; init; }
    public DateTime? ReviewedAt { get; init; }
}

// DTO chi tiết một tài khoản quản trị dùng cho GET /api/governance-accounts/{id}.
public sealed class GovernanceAccountDetailDto
{
    public long GovernanceAccountId { get; init; }
    public long UserId { get; init; }
    public string GovernanceRole { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }

    // Lịch sử hành động quản trị (xử phạt, xóa dữ liệu, v.v.) liên quan đến tài khoản.
    public IReadOnlyList<GovernanceActionSummaryDto> ActionHistory { get; init; } = [];

    // Danh sách yêu cầu xác minh gắn với tài khoản này.
    public IReadOnlyList<VerificationRequestSummaryDto> VerificationRequests { get; init; } = [];
}
