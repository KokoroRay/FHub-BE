using System;
using System.Collections.Generic;

namespace Governance.Domain.Entities;

public class SupportTicket
{
    public int SupportTicketId { get; set; }
    public int UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Status { get; set; } = "OPEN";
    public string Priority { get; set; } = "MEDIUM";
    public int? AssignedStaffId { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<TicketReply> TicketReplies { get; set; } = new List<TicketReply>();
    public virtual ICollection<ModerationRecord> ModerationRecords { get; set; } = new List<ModerationRecord>();
}
