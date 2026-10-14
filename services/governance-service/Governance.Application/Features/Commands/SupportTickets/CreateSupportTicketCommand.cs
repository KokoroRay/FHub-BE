using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Governance.Application.DTOs.SupportTickets;
using Governance.Application.Interfaces;
using Governance.Application.Validators.SupportTickets;
using Governance.Domain.Constants;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Commands.SupportTickets;

public class CreateSupportTicketCommand : IRequest<SupportTicketDto>
{
    public long SubmitterUserId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Priority { get; set; }
}

public class CreateSupportTicketCommandHandler : IRequestHandler<CreateSupportTicketCommand, SupportTicketDto>
{
    private static readonly char[] AlphanumericChars = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ".ToCharArray();
    private readonly ISupportTicketRepository _supportTicketRepository;
    private readonly IMapper _mapper;

    public CreateSupportTicketCommandHandler(ISupportTicketRepository supportTicketRepository, IMapper mapper)
    {
        _supportTicketRepository = supportTicketRepository;
        _mapper = mapper;
    }

    public async Task<SupportTicketDto> Handle(CreateSupportTicketCommand request, CancellationToken cancellationToken)
    {
        // 1. Check max active tickets per student quota
        var activeCount = await _supportTicketRepository.CountActiveBySubmitterIdAsync(request.SubmitterUserId, cancellationToken);
        if (activeCount >= SupportTicketConstants.Limits.MaxActiveTicketsPerStudent)
        {
            throw new ConflictException(
                $"You have reached the maximum allowed limit of {SupportTicketConstants.Limits.MaxActiveTicketsPerStudent} active support ticket(s). " +
                "Please wait until existing tickets are resolved or close unnecessary tickets before creating a new one.");
        }

        // 2. Anti-spam creation cooldown check (60 seconds)
        var latestCreationTime = await _supportTicketRepository.GetLatestTicketCreationTimeAsync(request.SubmitterUserId, cancellationToken);
        if (latestCreationTime.HasValue)
        {
            var elapsed = DateTime.UtcNow - latestCreationTime.Value;
            if (elapsed < SupportTicketConstants.Limits.CreateTicketCooldown)
            {
                var remainingSeconds = (int)Math.Ceiling((SupportTicketConstants.Limits.CreateTicketCooldown - elapsed).TotalSeconds);
                throw new ConflictException(
                    $"Please wait {remainingSeconds} second(s) before creating another support ticket.");
            }
        }

        // 3. Generate unique TicketNumber with collision retry
        var ticketNumber = string.Empty;
        var generated = false;
        for (var attempt = 0; attempt < SupportTicketConstants.Limits.TicketNumberGenerationAttempts; attempt++)
        {
            var candidate = GenerateTicketNumber();
            var exists = await _supportTicketRepository.ExistsByTicketNumberAsync(candidate, cancellationToken);
            if (!exists)
            {
                ticketNumber = candidate;
                generated = true;
                break;
            }
        }

        if (!generated)
        {
            ticketNumber = $"TK-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        }

        // 4. Normalize and create entity
        var normalizedPriority = string.IsNullOrWhiteSpace(request.Priority)
            ? SupportTicketConstants.Priorities.Normal
            : SupportTicketTextRules.NormalizeCode(request.Priority);

        var ticket = new SupportTicket
        {
            SubmitterUserId = request.SubmitterUserId,
            TicketNumber = ticketNumber,
            Subject = SupportTicketTextRules.NormalizeSingleLine(request.Subject),
            Category = SupportTicketTextRules.NormalizeCode(request.Category),
            Description = request.Description.Trim(),
            Priority = normalizedPriority,
            Status = SupportTicketConstants.Statuses.Open,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _supportTicketRepository.AddAsync(ticket, cancellationToken);
        await _supportTicketRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<SupportTicketDto>(ticket);
    }

    private static string GenerateTicketNumber()
    {
        var randomBytes = new byte[5];
        RandomNumberGenerator.Fill(randomBytes);
        var sb = new StringBuilder(5);
        foreach (var b in randomBytes)
        {
            sb.Append(AlphanumericChars[b % AlphanumericChars.Length]);
        }
        return $"TK-{DateTime.UtcNow:yyyyMMdd}-{sb}";
    }
}

