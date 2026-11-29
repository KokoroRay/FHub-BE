using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace Governance.Domain.Entities;

// Thực thể lưu trữ từng tin nhắn phản hồi hoặc ghi chú nội bộ trong phiếu hỗ trợ
public class SupportTicketMessage
{
    public long SupportTicketMessageId { get; set; }
    public long SupportTicketId { get; set; }
    public long SenderId { get; set; }
    public string SenderType { get; set; } = "USER";
    public string Body { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
    public bool IsInternalNote { get; set; } = false;
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public DateTime? EditedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    // Bí danh tương thích ngược cho SenderId (không ánh xạ DB)
    [NotMapped]
    public long SenderAccountId
    {
        get => SenderId;
        set => SenderId = value;
    }

    public SupportTicket SupportTicket { get; set; } = null!;
}
