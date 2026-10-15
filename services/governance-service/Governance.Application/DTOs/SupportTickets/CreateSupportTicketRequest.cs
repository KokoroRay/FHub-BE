namespace Governance.Application.DTOs.SupportTickets;

public class CreateSupportTicketRequest
{
    public string Subject { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Priority { get; set; }
}

