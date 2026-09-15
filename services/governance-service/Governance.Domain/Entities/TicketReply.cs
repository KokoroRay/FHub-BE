using System;

namespace Governance.Domain.Entities;

public class TicketReply
{
    public int TicketReplyId { get; set; }
    public int SupportTicketId { get; set; }
    public int SenderId { get; set; }
    public bool IsStaffReply { get; set; } = false;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual SupportTicket? SupportTicket { get; set; }
}
