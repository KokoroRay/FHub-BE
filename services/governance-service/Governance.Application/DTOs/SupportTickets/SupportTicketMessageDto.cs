using System;

namespace Governance.Application.DTOs.SupportTickets;

// DTO biểu diễn một tin nhắn hoặc ghi chú nội bộ trong phiếu hỗ trợ.
public class SupportTicketMessageDto
{
    public long SupportTicketMessageId { get; set; }
    public long SupportTicketId { get; set; }
    public long SenderAccountId { get; set; }
    public long SenderId
    {
        get => SenderAccountId;
        set => SenderAccountId = value;
    }
    public string SenderType { get; set; } = "USER";
    public string Body { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
    public bool IsInternalNote { get; set; }
    public DateTime SentAt { get; set; }
    public DateTime? EditedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
