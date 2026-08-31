using System;

namespace Governance.Domain.Entities;

public class TicketReply
{
    public int TicketReplyId { get; set; }
    public int SupportTicketId { get; set; }
    public int UserId { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual SupportTicket? SupportTicket { get; set; }
}
