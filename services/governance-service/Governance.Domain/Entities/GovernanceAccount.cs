using System;
using System.Collections.Generic;

namespace Governance.Domain.Entities;

public class GovernanceAccount
{
    public long GovernanceAccountId { get; set; }
    public long UserId { get; set; }
    public string GovernanceRole { get; set; } = "USER";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ContentReport> SubmittedReports { get; set; } = new List<ContentReport>();
    public ICollection<ContentReport> ReviewedReports { get; set; } = new List<ContentReport>();
    public ICollection<ManualVerificationRequest> SubmittedVerificationRequests { get; set; } = new List<ManualVerificationRequest>();
    public ICollection<ManualVerificationRequest> ReviewedVerificationRequests { get; set; } = new List<ManualVerificationRequest>();
    public ICollection<SupportTicket> SubmittedSupportTickets { get; set; } = new List<SupportTicket>();
    public ICollection<SupportTicket> HandledSupportTickets { get; set; } = new List<SupportTicket>();
    public ICollection<SupportTicketMessage> SentSupportTicketMessages { get; set; } = new List<SupportTicketMessage>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
    public ICollection<GovernanceAction> PerformedGovernanceActions { get; set; } = new List<GovernanceAction>();
    public ICollection<GovernanceAction> TargetedGovernanceActions { get; set; } = new List<GovernanceAction>();
}
