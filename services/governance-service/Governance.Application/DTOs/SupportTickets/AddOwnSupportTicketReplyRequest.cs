namespace Governance.Application.DTOs.SupportTickets;

// Dữ liệu yêu cầu người dùng gửi phản hồi vào phiếu hỗ trợ của chính mình.
public class AddOwnSupportTicketReplyRequest
{
    public string Body { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
}

