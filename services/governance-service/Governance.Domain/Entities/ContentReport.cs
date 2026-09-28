using System;
using System.Collections.Generic;

namespace Governance.Domain.Entities;

public class ContentReport
{
    public long ContentReportId { get; set; }
    public long ReporterAccountId { get; set; }
    public long? ReviewerAccountId { get; set; }
    public string TargetType { get; set; } = string.Empty;
    public long TargetId { get; set; }
    public string ReasonCode { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? EvidenceUrl { get; set; }
    public string Status { get; set; } = "PENDING";
    public string? ResolutionNote { get; set; }
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }

    public GovernanceAccount ReporterAccount { get; set; } = null!;
    public GovernanceAccount? ReviewerAccount { get; set; }
    public ICollection<GovernanceAction> GovernanceActions { get; set; } = new List<GovernanceAction>();
}
