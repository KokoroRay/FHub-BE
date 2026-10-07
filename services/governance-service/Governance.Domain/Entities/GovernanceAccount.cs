using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace Governance.Domain.Entities;

public class GovernanceAccount
{
    public long GovernanceAccountId { get; set; }
    public long StaffId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public long UserId
    {
        get => StaffId;
        set => StaffId = value;
    }

    [NotMapped]
    public string GovernanceRole { get; set; } = "STAFF";

    public ICollection<ContentReport> ReviewedReports { get; set; } = new List<ContentReport>();
    public ICollection<ManualVerificationRequest> ReviewedVerificationRequests { get; set; } = new List<ManualVerificationRequest>();
    public ICollection<SupportTicket> HandledSupportTickets { get; set; } = new List<SupportTicket>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
    public ICollection<GovernanceAction> PerformedGovernanceActions { get; set; } = new List<GovernanceAction>();
}
