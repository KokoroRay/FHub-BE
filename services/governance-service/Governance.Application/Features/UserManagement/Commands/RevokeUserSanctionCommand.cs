using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Governance.Application.DTOs.UserManagement;
using Governance.Application.Interfaces;
using Governance.Application.Interfaces.Clients;
using Governance.Application.Interfaces.Messaging;
using Governance.Domain.Events;
using Governance.Domain.Exceptions;

namespace Governance.Application.Features.UserManagement.Commands;

public record RevokeUserSanctionCommand(
    int UserId,
    int StaffId,
    RevokeSanctionRequest Request
) : IRequest<bool>;

public class RevokeUserSanctionCommandHandler : IRequestHandler<RevokeUserSanctionCommand, bool>
{
    private readonly IGovernanceDbContext _context;
    private readonly IIdentityServiceClient _identityClient;
    private readonly IKafkaEventProducer _kafkaProducer;

    public RevokeUserSanctionCommandHandler(
        IGovernanceDbContext context,
        IIdentityServiceClient identityClient,
        IKafkaEventProducer kafkaProducer)
    {
        _context = context;
        _identityClient = identityClient;
        _kafkaProducer = kafkaProducer;
    }

    public async Task<bool> Handle(RevokeUserSanctionCommand command, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var activeSanctions = await _context.UserSanctions
            .Where(s => s.UserId == command.UserId && s.IsActive && (s.EndDate == null || s.EndDate > now))
            .ToListAsync(cancellationToken);

        if (activeSanctions.Count == 0)
        {
            throw new NotFoundException("No active sanctions found for this user to revoke.");
        }

        foreach (var sanction in activeSanctions)
        {
            sanction.IsActive = false;
            sanction.RevokedAt = now;
            sanction.RevokedByStaffId = command.StaffId;
            sanction.RevokeReason = command.Request.Reason;
            sanction.UpdatedAt = now;
        }

        await _context.SaveChangesAsync(cancellationToken);

        // Restore user status to Active in Identity Service
        await _identityClient.UpdateUserStatusAsync(command.UserId, "Active", cancellationToken);

        // Publish event to Kafka
        foreach (var sanction in activeSanctions)
        {
            await _kafkaProducer.PublishAsync("governance.user-sanction.revoked", new UserSanctionRevokedEvent
            {
                UserSanctionId = sanction.UserSanctionId,
                UserId = command.UserId,
                StaffId = command.StaffId,
                RevokeReason = command.Request.Reason,
                OccurredAt = now
            }, cancellationToken);
        }

        return true;
    }
}
