using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Application.DTOs.SupportTickets;

namespace Governance.Application.Features.Commands.SupportTickets;

public class AddSupportTicketReplyCommand : IRequest<SupportTicketMessageDto>
{
    public long SupportTicketId { get; set; }
    public long SenderAccountId { get; set; }
    public string Body { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
    public bool IsInternalNote { get; set; }
}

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
        var ticket = await _supportTicketRepository.GetByIdAsync(request.SupportTicketId, cancellationToken);
        if (ticket == null)
        {
            throw new Governance.Domain.Exceptions.NotFoundException("SupportTicket", request.SupportTicketId);
        }

        var message = new SupportTicketMessage
        {
            SupportTicketId = request.SupportTicketId,
            SenderAccountId = request.SenderAccountId,
            Body = request.Body,
            AttachmentUrl = request.AttachmentUrl,
            IsInternalNote = request.IsInternalNote,
            SentAt = DateTime.UtcNow
        };

        await _supportTicketRepository.AddMessageAsync(message, cancellationToken);
        
        ticket.UpdatedAt = DateTime.UtcNow;
        // Optionally update the handler account id if an admin replies.
        
        await _supportTicketRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<SupportTicketMessageDto>(message);
    }
}
