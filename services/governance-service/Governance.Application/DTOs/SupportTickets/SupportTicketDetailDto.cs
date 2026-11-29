using System;
using System.Collections.Generic;

namespace Governance.Application.DTOs.SupportTickets;

// DTO chi tiết phiếu hỗ trợ kèm danh sách tin nhắn trao đổi.
public class SupportTicketDetailDto
{
    public long SupportTicketId { get; set; }
    public long SubmitterAccountId { get; set; }
    public long SubmitterUserId
    {
        get => SubmitterAccountId;
        set => SubmitterAccountId = value;
    }
    public long? HandlerAccountId { get; set; }
    public long? HandlerGovernanceAccountId
    {
        get => HandlerAccountId;
        set => HandlerAccountId = value;
    }
    public string TicketNumber { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }

    public IReadOnlyList<SupportTicketMessageDto> Messages { get; set; } = new List<SupportTicketMessageDto>();
}
