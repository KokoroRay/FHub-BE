using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Governance.Application.Interfaces;
using Governance.Application.DTOs.SupportTickets;

namespace Governance.Application.Features.Commands.SupportTickets;

public class UpdateSupportTicketStatusCommand : IRequest<SupportTicketDto>
{
    public long SupportTicketId { get; set; }
    public string Status { get; set; } = string.Empty;
    public long? HandlerAccountId { get; set; }
}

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

        ticket.Status = request.Status;
        ticket.UpdatedAt = DateTime.UtcNow;

        if (request.HandlerAccountId.HasValue)
        {
            ticket.HandlerAccountId = request.HandlerAccountId;
        }

        if (request.Status == "RESOLVED")
        {
            ticket.ResolvedAt = DateTime.UtcNow;
        }
        else if (request.Status == "CLOSED")
        {
            ticket.ClosedAt = DateTime.UtcNow;
        }

        await _supportTicketRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<SupportTicketDto>(ticket);
    }
}
