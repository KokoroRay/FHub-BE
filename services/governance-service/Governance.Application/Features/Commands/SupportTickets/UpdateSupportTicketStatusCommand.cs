using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Governance.Application.Interfaces;
using Governance.Application.DTOs.SupportTickets;

namespace Governance.Application.Features.Commands.SupportTickets;

// Lệnh nhân sự quản trị cập nhật trạng thái xử lý của phiếu hỗ trợ.
public class UpdateSupportTicketStatusCommand : IRequest<SupportTicketDto>
{
    public long SupportTicketId { get; set; }
    public string Status { get; set; } = string.Empty;
    public long? HandlerAccountId { get; set; }
}

// Handler cập nhật trạng thái phiếu hỗ trợ cùng mốc thời gian ResolvedAt/ClosedAt tương ứng.
public class UpdateSupportTicketStatusCommandHandler : IRequestHandler<UpdateSupportTicketStatusCommand, SupportTicketDto>
{
    private readonly ISupportTicketRepository _supportTicketRepository;
    private readonly AutoMapper.IMapper _mapper;

    public UpdateSupportTicketStatusCommandHandler(ISupportTicketRepository supportTicketRepository, AutoMapper.IMapper mapper)
    {
        _supportTicketRepository = supportTicketRepository;
        _mapper = mapper;
    }

    public async Task<SupportTicketDto> Handle(UpdateSupportTicketStatusCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _supportTicketRepository.GetByIdAsync(request.SupportTicketId, cancellationToken);
        if (ticket == null)
        {
            throw new Governance.Domain.Exceptions.NotFoundException("SupportTicket", request.SupportTicketId);
        }

        var normalizedStatus = request.Status.Trim().ToUpper();

        if (string.Equals(ticket.Status, normalizedStatus, StringComparison.OrdinalIgnoreCase))
        {
            throw new Governance.Domain.Exceptions.ConflictException($"Support ticket '{request.SupportTicketId}' is already in status '{normalizedStatus}'.");
        }

        // BR-83: Không được mở lại ticket quá 7 ngày sau khi đóng hoặc giải quyết (ưu tiên mốc đóng)
        if ((string.Equals(ticket.Status, "CLOSED", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ticket.Status, "RESOLVED", StringComparison.OrdinalIgnoreCase))
            && normalizedStatus is "OPEN" or "IN_PROGRESS" or "ON_HOLD" or "WAITING")
        {
            var referenceCloseTime = ticket.ClosedAt ?? ticket.ResolvedAt;
            if (referenceCloseTime.HasValue
                && (DateTime.UtcNow - referenceCloseTime.Value) > Governance.Domain.Constants.SupportTicketConstants.Limits.ReopenWindow)
            {
                throw new Governance.Domain.Exceptions.ConflictException("Support ticket cannot be reopened more than 7 days after it was closed or resolved.");
            }
        }

        ticket.Status = normalizedStatus;
        ticket.UpdatedAt = DateTime.UtcNow;

        if (request.HandlerAccountId.HasValue)
        {
            ticket.HandlerAccountId = request.HandlerAccountId;
        }

        if (normalizedStatus == "RESOLVED")
        {
            ticket.ResolvedAt = DateTime.UtcNow;
        }
        else if (normalizedStatus == "CLOSED")
        {
            ticket.ClosedAt = DateTime.UtcNow;
            if (!ticket.ResolvedAt.HasValue)
            {
                ticket.ResolvedAt = DateTime.UtcNow;
            }
        }
        else if (normalizedStatus is "OPEN" or "IN_PROGRESS" or "ON_HOLD" or "WAITING")
        {
            ticket.ResolvedAt = null;
            ticket.ClosedAt = null;
        }

        await _supportTicketRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<SupportTicketDto>(ticket);
    }
}
