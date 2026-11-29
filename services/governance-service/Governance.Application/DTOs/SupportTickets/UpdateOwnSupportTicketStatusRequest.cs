namespace Governance.Application.DTOs.SupportTickets;

// Dữ liệu yêu cầu người dùng tự cập nhật trạng thái phiếu hỗ trợ của mình.
public class UpdateOwnSupportTicketStatusRequest
{
    public string Status { get; set; } = string.Empty;
}

