using System;

namespace Governance.Domain.Entities;

public class ManualVerificationRequest
{
    public long ManualVerificationRequestId { get; set; }
    public long RequesterAccountId { get; set; }
    public long? ReviewerAccountId { get; set; }
    public string VerificationType { get; set; } = string.Empty;
    public string? StudentCode { get; set; }
    public string? EvidenceUrl { get; set; }
    public string? RequestReason { get; set; }
    public string Status { get; set; } = "PENDING";
    public string? ReviewNote { get; set; }
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }

    public GovernanceAccount RequesterAccount { get; set; } = null!;
    public GovernanceAccount? ReviewerAccount { get; set; }
}
