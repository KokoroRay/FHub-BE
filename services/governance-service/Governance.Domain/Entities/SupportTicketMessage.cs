using System;

namespace Governance.Domain.Entities;

public class SupportTicketMessage
{
    public long SupportTicketMessageId { get; set; }
    public long SupportTicketId { get; set; }
    public long SenderAccountId { get; set; }
    public string Body { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
    public bool IsInternalNote { get; set; } = false;
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public DateTime? EditedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    public SupportTicket SupportTicket { get; set; } = null!;
    public GovernanceAccount SenderAccount { get; set; } = null!;
}
