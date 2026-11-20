using System;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using MediatR;
using Governance.Application.DTOs.SupportTickets;
using Governance.Application.Interfaces;

namespace Governance.Application.Features.Commands.SupportTickets;

public class AssignSupportTicketCommand : IRequest<SupportTicketDto>
{
    public long SupportTicketId { get; set; }
    public long HandlerAccountId { get; set; }
}

public class AssignSupportTicketCommandHandler : IRequestHandler<AssignSupportTicketCommand, SupportTicketDto>
{
    private readonly ISupportTicketRepository _supportTicketRepository;
    private readonly IMapper _mapper;

    public AssignSupportTicketCommandHandler(ISupportTicketRepository supportTicketRepository, IMapper mapper)
    {
        _supportTicketRepository = supportTicketRepository;
        _mapper = mapper;
    }

    public async Task<SupportTicketDto> Handle(AssignSupportTicketCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _supportTicketRepository.GetByIdAsync(request.SupportTicketId, cancellationToken);
        if (ticket == null)
        {
            throw new Governance.Domain.Exceptions.NotFoundException("SupportTicket", request.SupportTicketId);
        }

        ticket.HandlerAccountId = request.HandlerAccountId;

        if (string.Equals(ticket.Status, "OPEN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(ticket.Status, "PENDING", StringComparison.OrdinalIgnoreCase)
            || string.Equals(ticket.Status, "WAITING", StringComparison.OrdinalIgnoreCase))
        {
            ticket.Status = "IN_PROGRESS";
            ticket.ResolvedAt = null;
            ticket.ClosedAt = null;
        }

        ticket.UpdatedAt = DateTime.UtcNow;

        await _supportTicketRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<SupportTicketDto>(ticket);
    }
}
