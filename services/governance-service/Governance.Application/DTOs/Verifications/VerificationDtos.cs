namespace Governance.Application.DTOs.Verifications;

/// <summary>
/// Request body for Admin to process (approve or reject) a manual verification request.
/// </summary>
public sealed class ProcessVerificationRequest
{
    /// <summary>New status: APPROVED | REJECTED</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>Admin's review note (reason for approval or rejection).</summary>
    public string? ReviewNote { get; init; }
}

/// <summary>
/// DTO returned after processing a verification request.
/// </summary>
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
