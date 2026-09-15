using System;
using System.Collections.Generic;

namespace Governance.Domain.Entities;

public class ModerationRecord
{
    public int ModerationRecordId { get; set; }
    public int? SupportTicketId { get; set; }
    public int? TargetId { get; set; }
    public string TargetType { get; set; } = string.Empty;
    public int ModeratorId { get; set; }
    public string ActionTaken { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual SupportTicket? SupportTicket { get; set; }
    public virtual ICollection<Report> Reports { get; set; } = new List<Report>();
}
