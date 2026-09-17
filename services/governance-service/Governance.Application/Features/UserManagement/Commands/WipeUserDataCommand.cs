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

public record WipeUserDataCommand(
    int UserId,
    int AdminId,
    WipeUserDataRequest Request
) : IRequest<WipeUserDataResultDto>;

public class WipeUserDataCommandHandler : IRequestHandler<WipeUserDataCommand, WipeUserDataResultDto>
{
    private readonly IGovernanceDbContext _context;
    private readonly IIdentityServiceClient _identityClient;
    private readonly IProfileServiceClient _profileClient;
    private readonly IKafkaEventProducer _kafkaProducer;

    public WipeUserDataCommandHandler(
        IGovernanceDbContext context,
        IIdentityServiceClient identityClient,
        IProfileServiceClient profileClient,
        IKafkaEventProducer kafkaProducer)
    {
        _context = context;
        _identityClient = identityClient;
        _profileClient = profileClient;
        _kafkaProducer = kafkaProducer;
    }

    public async Task<WipeUserDataResultDto> Handle(WipeUserDataCommand command, CancellationToken cancellationToken)
    {
        // 1. Verify target user
        var targetUser = await _identityClient.GetUserByIdAsync(command.UserId, cancellationToken);
        if (targetUser == null)
        {
            throw new NotFoundException("User", command.UserId);
        }

        // 2. Protection: Cannot wipe Admin accounts
        if (targetUser.Roles.Any(r => r.Equals("Admin", StringComparison.OrdinalIgnoreCase)) ||
            (targetUser.RoleName != null && targetUser.RoleName.Equals("Admin", StringComparison.OrdinalIgnoreCase)))
        {
            throw new ForbiddenException("Cannot wipe system administrator accounts.");
        }

        // 3. Clean up and deactivate sanctions in Governance DB
        var userSanctions = await _context.UserSanctions
            .Where(s => s.UserId == command.UserId)
            .ToListAsync(cancellationToken);

        foreach (var s in userSanctions)
        {
            s.IsActive = false;
            s.Reason = "[WIPED DATA] " + s.Reason;
            s.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);

        // 4. Request PII wipe in Identity Service (mask email, clear passwords, revoke tokens)
        var identityWiped = await _identityClient.WipeUserDataAsync(command.UserId, command.Request.Reason, cancellationToken);

        // 5. Request PII wipe in Profile Service (anonymize display name, clear bio, avatar)
        var profileWiped = await _profileClient.WipeUserProfileAsync(command.UserId, cancellationToken);

        // 6. Publish GDPR AccountWipedEvent to Kafka
        var now = DateTime.UtcNow;
        await _kafkaProducer.PublishAsync("governance.account.wiped", new AccountWipedEvent
        {
            UserId = command.UserId,
            AdminId = command.AdminId,
            Reason = command.Request.Reason,
            OccurredAt = now
        }, cancellationToken);

        return new WipeUserDataResultDto
        {
            UserId = command.UserId,
            IsWiped = identityWiped,
            Message = $"User account (ID: {command.UserId}) has been permanently wiped and anonymized in compliance with GDPR.",
            WipedAt = now
        };
    }
}
