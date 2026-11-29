using System;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Governance.Application.DTOs.SupportTickets;
using Governance.Application.Interfaces;
using Governance.Domain.Constants;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Commands.SupportTickets;

// Lệnh người dùng tự đóng hoặc mở lại phiếu hỗ trợ của chính mình.
public class UpdateOwnSupportTicketStatusCommand : IRequest<SupportTicketDto>
{
    public long SupportTicketId { get; set; }
    public long SubmitterUserId { get; set; }
    public string Status { get; set; } = string.Empty;
}

// Handler kiểm tra quyền sở hữu và giới hạn mở lại phiếu khi người dùng tự đổi trạng thái.
public class UpdateOwnSupportTicketStatusCommandHandler : IRequestHandler<UpdateOwnSupportTicketStatusCommand, SupportTicketDto>
{
    private readonly ISupportTicketRepository _supportTicketRepository;
    private readonly IMapper _mapper;

    public UpdateOwnSupportTicketStatusCommandHandler(ISupportTicketRepository supportTicketRepository, IMapper mapper)
    {
        _supportTicketRepository = supportTicketRepository;
        _mapper = mapper;
    }

    public async Task<SupportTicketDto> Handle(UpdateOwnSupportTicketStatusCommand request, CancellationToken cancellationToken)
    {
        // Bước 1: Kiểm tra phiếu tồn tại và thuộc về đúng người gửi
        var ticket = await _supportTicketRepository.GetByIdAsync(request.SupportTicketId, cancellationToken);
        if (ticket == null || ticket.SubmitterUserId != request.SubmitterUserId)
        {
            throw new NotFoundException("SupportTicket", request.SupportTicketId);
        }

        var normalizedStatus = request.Status.Trim().ToUpperInvariant();

        if (string.Equals(ticket.Status, normalizedStatus, StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException($"Support ticket '{request.SupportTicketId}' is already in status '{normalizedStatus}'.");
        }

        // Bước 2: Áp dụng chuyển trạng thái (CLOSED hoặc OPEN trong thời hạn cho phép)
        if (string.Equals(normalizedStatus, SupportTicketConstants.Statuses.Closed, StringComparison.OrdinalIgnoreCase))
        {
            // Sinh viên chủ động đóng phiếu hỗ trợ
            ticket.Status = SupportTicketConstants.Statuses.Closed;
            ticket.ClosedAt = DateTime.UtcNow;
            if (!ticket.ResolvedAt.HasValue)
            {
                ticket.ResolvedAt = DateTime.UtcNow;
            }
        }
        else if (string.Equals(normalizedStatus, SupportTicketConstants.Statuses.Open, StringComparison.OrdinalIgnoreCase))
        {
            // Sinh viên mở lại phiếu trong thời hạn cho phép (7 ngày)
            var referenceCloseTime = ticket.ClosedAt ?? ticket.ResolvedAt;
            if (referenceCloseTime.HasValue && (DateTime.UtcNow - referenceCloseTime.Value) > SupportTicketConstants.Limits.ReopenWindow)
            {
                throw new ConflictException(
                    $"Cannot reopen support ticket '{request.SupportTicketId}' because it was closed more than {SupportTicketConstants.Limits.ReopenWindow.TotalDays} days ago. Please submit a new ticket.");
            }

            ticket.Status = SupportTicketConstants.Statuses.Open;
            ticket.ClosedAt = null;
        }
        else
        {
            throw new GovernanceValidationException(
                "Status",
                $"Students are only permitted to transition ticket status to CLOSED or OPEN. Requested status: '{normalizedStatus}'.");
        }

        ticket.UpdatedAt = DateTime.UtcNow;
        await _supportTicketRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<SupportTicketDto>(ticket);
    }
}

