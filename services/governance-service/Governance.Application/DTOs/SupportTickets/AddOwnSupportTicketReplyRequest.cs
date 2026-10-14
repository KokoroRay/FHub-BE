namespace Governance.Application.DTOs.SupportTickets;

public class AddOwnSupportTicketReplyRequest
{
    public string Body { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
}

