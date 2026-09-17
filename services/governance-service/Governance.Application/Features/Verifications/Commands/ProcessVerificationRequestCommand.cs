using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Governance.Application.DTOs.Verifications;
using Governance.Application.Interfaces;
using Governance.Application.Interfaces.Clients;
using Governance.Application.Interfaces.Messaging;
using Governance.Domain.Events;
using Governance.Domain.Exceptions;

namespace Governance.Application.Features.Verifications.Commands;

public record ProcessVerificationRequestCommand(
    int VerificationRequestId,
    int StaffId,
    ProcessVerificationRequest Request
) : IRequest<VerificationRequestDto>;

public class ProcessVerificationRequestCommandHandler : IRequestHandler<ProcessVerificationRequestCommand, VerificationRequestDto>
{
    private readonly IGovernanceDbContext _context;
    private readonly IIdentityServiceClient _identityClient;
    private readonly IKafkaEventProducer _kafkaProducer;

    public ProcessVerificationRequestCommandHandler(
        IGovernanceDbContext context,
        IIdentityServiceClient identityClient,
        IKafkaEventProducer kafkaProducer)
    {
        _context = context;
        _identityClient = identityClient;
        _kafkaProducer = kafkaProducer;
    }

    public async Task<VerificationRequestDto> Handle(ProcessVerificationRequestCommand command, CancellationToken cancellationToken)
    {
        var requestEntity = await _context.AccountVerificationRequests
            .FirstOrDefaultAsync(v => v.VerificationRequestId == command.VerificationRequestId, cancellationToken);

        if (requestEntity == null)
        {
            throw new NotFoundException("AccountVerificationRequest", command.VerificationRequestId);
        }

        if (requestEntity.Status != "Pending")
        {
            throw new ConflictException($"This verification request has already been processed with status: {requestEntity.Status}.");
        }

        var now = DateTime.UtcNow;
        bool isApproved = command.Request.Action.Equals("Approve", StringComparison.OrdinalIgnoreCase);

        requestEntity.Status = isApproved ? "Approved" : "Rejected";
        requestEntity.ReviewedByStaffId = command.StaffId;
        requestEntity.ReviewerNotes = command.Request.ReviewerNotes;
        requestEntity.ReviewedAt = now;
        requestEntity.UpdatedAt = now;

        await _context.SaveChangesAsync(cancellationToken);

        // If approved, assign target role via Identity Service REST API
        if (isApproved)
        {
            await _identityClient.AssignRoleAsync(requestEntity.UserId, requestEntity.TargetRole, cancellationToken);
        }

        // Publish event to Kafka
        await _kafkaProducer.PublishAsync("governance.verification.processed", new AccountVerificationProcessedEvent
        {
            VerificationRequestId = requestEntity.VerificationRequestId,
            UserId = requestEntity.UserId,
            TargetRole = requestEntity.TargetRole,
            Status = requestEntity.Status,
            StaffId = command.StaffId,
            OccurredAt = now
        }, cancellationToken);

        return new VerificationRequestDto
        {
            VerificationRequestId = requestEntity.VerificationRequestId,
            UserId = requestEntity.UserId,
            TargetRole = requestEntity.TargetRole,
            FullName = requestEntity.FullName,
            PersonalEmail = requestEntity.PersonalEmail,
            StudentCode = requestEntity.StudentCode,
            EvidenceUrl = requestEntity.EvidenceUrl,
            Notes = requestEntity.Notes,
            Status = requestEntity.Status,
            ReviewedByStaffId = requestEntity.ReviewedByStaffId,
            ReviewerNotes = requestEntity.ReviewerNotes,
            ReviewedAt = requestEntity.ReviewedAt,
            CreatedAt = requestEntity.CreatedAt,
            UpdatedAt = requestEntity.UpdatedAt
        };
    }
}
