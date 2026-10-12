using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace Governance.Domain.Entities;

public class SupportTicket
{
    public long SupportTicketId { get; set; }
    public long SubmitterUserId { get; set; }
    public long? HandlerGovernanceAccountId { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = "NORMAL";
    public string Status { get; set; } = "OPEN";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }

    [NotMapped]
    public long SubmitterAccountId
    {
        get => SubmitterUserId;
        set => SubmitterUserId = value;
    }

    [NotMapped]
    public long? HandlerAccountId
    {
        get => HandlerGovernanceAccountId;
        set => HandlerGovernanceAccountId = value;
    }

    public GovernanceAccount? HandlerAccount { get; set; }
    public ICollection<SupportTicketMessage> Messages { get; set; } = new List<SupportTicketMessage>();
}
