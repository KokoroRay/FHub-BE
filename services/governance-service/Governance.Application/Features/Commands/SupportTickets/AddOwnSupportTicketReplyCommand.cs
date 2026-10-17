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

public class AddOwnSupportTicketReplyCommand : IRequest<SupportTicketMessageDto>
{
    public long SupportTicketId { get; set; }
    public long SubmitterUserId { get; set; }
    public string Body { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
}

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
        var ticket = await _supportTicketRepository.GetByIdAsync(request.SupportTicketId, cancellationToken);
        if (ticket == null || ticket.SubmitterUserId != request.SubmitterUserId)
        {
            throw new NotFoundException("SupportTicket", request.SupportTicketId);
        }

        if (string.Equals(ticket.Status, SupportTicketConstants.Statuses.Closed, StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException($"Cannot reply to support ticket '{request.SupportTicketId}' because it is already CLOSED.");
        }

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

        var message = new SupportTicketMessage
        {
            SupportTicketId = request.SupportTicketId,
            SenderId = request.SubmitterUserId,
            SenderType = SupportTicketConstants.SenderTypes.User,
            Body = request.Body.Trim(),
            AttachmentUrl = string.IsNullOrWhiteSpace(request.AttachmentUrl) ? null : request.AttachmentUrl.Trim(),
            IsInternalNote = false, // Enforced false for students
            SentAt = DateTime.UtcNow
        };

        await _supportTicketRepository.AddMessageAsync(message, cancellationToken);

        // When a student replies to a ticket waiting on them, transition to IN_PROGRESS so staff knows it's active
        if (string.Equals(ticket.Status, SupportTicketConstants.Statuses.Waiting, StringComparison.OrdinalIgnoreCase))
        {
            ticket.Status = SupportTicketConstants.Statuses.InProgress;
        }

        ticket.UpdatedAt = DateTime.UtcNow;

        await _supportTicketRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<SupportTicketMessageDto>(message);
    }
}

