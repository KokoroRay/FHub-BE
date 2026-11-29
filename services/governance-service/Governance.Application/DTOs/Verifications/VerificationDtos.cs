namespace Governance.Application.DTOs.Verifications;

// Dữ liệu yêu cầu quản trị viên duyệt hoặc từ chối yêu cầu xác minh thủ công.
public sealed class ProcessVerificationRequest
{
    // Trạng thái mới: APPROVED | REJECTED
    public string Status { get; init; } = string.Empty;

    // Ghi chú xét duyệt của quản trị viên (lý do chấp thuận hoặc từ chối)
    public string? ReviewNote { get; init; }
}

// DTO trả về sau khi xử lý yêu cầu xác minh thủ công.
public sealed class ManualVerificationRequestDto
{
    public long ManualVerificationRequestId { get; init; }
    public long RequesterAccountId { get; init; }
    public long? ReviewerAccountId { get; init; }
    public string VerificationType { get; init; } = string.Empty;
    public string? StudentCode { get; init; }
    public string? EvidenceUrl { get; init; }
    public string? RequestReason { get; init; }
    public string Status { get; init; } = string.Empty;
    public string? ReviewNote { get; init; }
    public DateTime SubmittedAt { get; init; }
    public DateTime? ReviewedAt { get; init; }
}
