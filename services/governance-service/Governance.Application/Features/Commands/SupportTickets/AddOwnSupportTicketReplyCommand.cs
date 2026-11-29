using System;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Governance.Application.DTOs.SupportTickets;
using Governance.Application.Interfaces;
using Governance.Domain.Constants;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Commands.SupportTickets;

// Lệnh người dùng gửi tin nhắn phản hồi vào phiếu hỗ trợ của chính mình.
public class AddOwnSupportTicketReplyCommand : IRequest<SupportTicketMessageDto>
{
    public long SupportTicketId { get; set; }
    public long SubmitterUserId { get; set; }
    public string Body { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
}

// Handler kiểm tra quyền sở hữu, chống gửi trùng và thêm phản hồi của người dùng vào phiếu hỗ trợ.
public class AddOwnSupportTicketReplyCommandHandler : IRequestHandler<AddOwnSupportTicketReplyCommand, SupportTicketMessageDto>
{
    private readonly ISupportTicketRepository _supportTicketRepository;
    private readonly IMapper _mapper;

    public AddOwnSupportTicketReplyCommandHandler(ISupportTicketRepository supportTicketRepository, IMapper mapper)
    {
        _supportTicketRepository = supportTicketRepository;
        _mapper = mapper;
    }

    public async Task<SupportTicketMessageDto> Handle(AddOwnSupportTicketReplyCommand request, CancellationToken cancellationToken)
    {
        // Bước 1: Kiểm tra phiếu tồn tại và thuộc về đúng người gửi
        var ticket = await _supportTicketRepository.GetByIdAsync(request.SupportTicketId, cancellationToken);
        if (ticket == null || ticket.SubmitterUserId != request.SubmitterUserId)
        {
            throw new NotFoundException("SupportTicket", request.SupportTicketId);
        }

        // Chặn phản hồi nếu phiếu đã ở trạng thái CLOSED
        if (string.Equals(ticket.Status, SupportTicketConstants.Statuses.Closed, StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException($"Cannot reply to support ticket '{request.SupportTicketId}' because it is already CLOSED.");
        }

        // Bước 2: Chống spam tin nhắn trùng nội dung trong khoảng thời gian gần đây
        var isDuplicate = await _supportTicketRepository.HasDuplicateRecentReplyAsync(
            request.SupportTicketId,
            request.SubmitterUserId,
            request.Body,
            SupportTicketConstants.Limits.DuplicateReplyWindow,
            cancellationToken);

        if (isDuplicate)
        {
            throw new ConflictException("A duplicate reply with identical content was recently submitted. Please wait before submitting again.");
        }

        // Bước 3: Tạo tin nhắn mới (luôn đặt IsInternalNote = false cho người dùng)
        var message = new SupportTicketMessage
        {
            SupportTicketId = request.SupportTicketId,
            SenderId = request.SubmitterUserId,
            SenderType = SupportTicketConstants.SenderTypes.User,
            Body = request.Body.Trim(),
            AttachmentUrl = string.IsNullOrWhiteSpace(request.AttachmentUrl) ? null : request.AttachmentUrl.Trim(),
            IsInternalNote = false, // Bắt buộc false đối với sinh viên
            SentAt = DateTime.UtcNow
        };

        await _supportTicketRepository.AddMessageAsync(message, cancellationToken);

        // Nếu phiếu đang ở trạng thái WAITING, chuyển sang IN_PROGRESS để nhân sự biết sinh viên đã phản hồi
        if (string.Equals(ticket.Status, SupportTicketConstants.Statuses.Waiting, StringComparison.OrdinalIgnoreCase))
        {
            ticket.Status = SupportTicketConstants.Statuses.InProgress;
        }

        ticket.UpdatedAt = DateTime.UtcNow;

        await _supportTicketRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<SupportTicketMessageDto>(message);
    }
}

