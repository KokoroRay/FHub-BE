using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Application.DTOs.SupportTickets;

namespace Governance.Application.Features.Commands.SupportTickets;

// Lệnh nhân sự quản trị gửi phản hồi hoặc ghi chú nội bộ vào phiếu hỗ trợ.
public class AddSupportTicketReplyCommand : IRequest<SupportTicketMessageDto>
{
    public long SupportTicketId { get; set; }
    public long SenderAccountId { get; set; }
    public string Body { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
    public bool IsInternalNote { get; set; }
}

// Handler xử lý thêm tin nhắn phản hồi của nhân sự, tự động chuyển trạng thái và gán người xử lý nếu chưa có.
public class AddSupportTicketReplyCommandHandler : IRequestHandler<AddSupportTicketReplyCommand, SupportTicketMessageDto>
{
    private readonly ISupportTicketRepository _supportTicketRepository;
    private readonly AutoMapper.IMapper _mapper;

    public AddSupportTicketReplyCommandHandler(ISupportTicketRepository supportTicketRepository, AutoMapper.IMapper mapper)
    {
        _supportTicketRepository = supportTicketRepository;
        _mapper = mapper;
    }

    public async Task<SupportTicketMessageDto> Handle(AddSupportTicketReplyCommand request, CancellationToken cancellationToken)
    {
        // Bước 1: Tải phiếu hỗ trợ và kiểm tra trạng thái chưa bị đóng
        var ticket = await _supportTicketRepository.GetByIdAsync(request.SupportTicketId, cancellationToken);
        if (ticket == null)
        {
            throw new Governance.Domain.Exceptions.NotFoundException("SupportTicket", request.SupportTicketId);
        }

        if (string.Equals(ticket.Status, "CLOSED", StringComparison.OrdinalIgnoreCase))
        {
            throw new Governance.Domain.Exceptions.ConflictException($"Cannot reply to support ticket '{request.SupportTicketId}' because it is already CLOSED.");
        }

        // Bước 2: Chống gửi trùng nội dung trong vòng 1 phút
        var isDuplicate = await _supportTicketRepository.HasDuplicateRecentReplyAsync(
            request.SupportTicketId,
            request.SenderAccountId,
            request.Body,
            TimeSpan.FromMinutes(1),
            cancellationToken);

        if (isDuplicate)
        {
            throw new Governance.Domain.Exceptions.ConflictException("A duplicate reply with identical content was recently submitted. Please wait before submitting again.");
        }

        // Bước 3: Lưu tin nhắn phản hồi của nhân sự và cập nhật trạng thái/người phụ trách phiếu
        var message = new SupportTicketMessage
        {
            SupportTicketId = request.SupportTicketId,
            SenderAccountId = request.SenderAccountId,
            SenderType = "STAFF",
            Body = request.Body.Trim(),
            AttachmentUrl = string.IsNullOrWhiteSpace(request.AttachmentUrl) ? null : request.AttachmentUrl.Trim(),
            IsInternalNote = request.IsInternalNote,
            SentAt = DateTime.UtcNow
        };

        await _supportTicketRepository.AddMessageAsync(message, cancellationToken);
        
        ticket.UpdatedAt = DateTime.UtcNow;

        if (string.Equals(ticket.Status, "OPEN", StringComparison.OrdinalIgnoreCase))
        {
            ticket.Status = "IN_PROGRESS";
        }

        if (!ticket.HandlerAccountId.HasValue)
        {
            ticket.HandlerAccountId = request.SenderAccountId;
        }
        
        await _supportTicketRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<SupportTicketMessageDto>(message);
    }
}
