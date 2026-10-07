using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace Governance.Domain.Entities;

public class ManualVerificationRequest
{
    public long ManualVerificationRequestId { get; set; }
    public long RequesterUserId { get; set; }
    public long? ReviewerGovernanceAccountId { get; set; }
    public string VerificationType { get; set; } = string.Empty;
    public string? StudentCode { get; set; }
    public string? EvidenceUrl { get; set; }
    public string? RequestReason { get; set; }
    public string Status { get; set; } = "PENDING";
    public string? ReviewNote { get; set; }
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }

    [NotMapped]
    public long RequesterAccountId
    {
        get => RequesterUserId;
        set => RequesterUserId = value;
    }

    [NotMapped]
    public long? ReviewerAccountId
    {
        get => ReviewerGovernanceAccountId;
        set => ReviewerGovernanceAccountId = value;
    }

    public GovernanceAccount? ReviewerAccount { get; set; }
}
