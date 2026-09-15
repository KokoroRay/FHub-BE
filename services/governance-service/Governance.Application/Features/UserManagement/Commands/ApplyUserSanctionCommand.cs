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
using Governance.Domain.Entities;
using Governance.Domain.Events;
using Governance.Domain.Exceptions;

namespace Governance.Application.Features.UserManagement.Commands;

public record ApplyUserSanctionCommand(
    int UserId,
    int StaffId,
    ApplySanctionRequest Request
) : IRequest<UserSanctionDto>;

public class ApplyUserSanctionCommandHandler : IRequestHandler<ApplyUserSanctionCommand, UserSanctionDto>
{
    private readonly IGovernanceDbContext _context;
    private readonly IIdentityServiceClient _identityClient;
    private readonly IKafkaEventProducer _kafkaProducer;

    public ApplyUserSanctionCommandHandler(
        IGovernanceDbContext context,
        IIdentityServiceClient identityClient,
        IKafkaEventProducer kafkaProducer)
    {
        _context = context;
        _identityClient = identityClient;
        _kafkaProducer = kafkaProducer;
    }

    public async Task<UserSanctionDto> Handle(ApplyUserSanctionCommand command, CancellationToken cancellationToken)
    {
        // 1. Validate target user in Identity Service
        var targetUser = await _identityClient.GetUserByIdAsync(command.UserId, cancellationToken);
        if (targetUser == null)
        {
            throw new NotFoundException("User", command.UserId);
        }

        // 2. Enterprise Protection Guard: Cannot sanction Admin or oneself
        if (targetUser.Roles.Any(r => r.Equals("Admin", StringComparison.OrdinalIgnoreCase)) ||
            (targetUser.RoleName != null && targetUser.RoleName.Equals("Admin", StringComparison.OrdinalIgnoreCase)))
        {
            throw new ForbiddenException("Cannot apply disciplinary sanctions to system administrators.");
        }

        if (command.UserId == command.StaffId)
        {
            throw new BadRequestException("Staff members cannot apply disciplinary sanctions to their own accounts.");
        }

        // 3. Deactivate previous active sanctions of the same type
        var existingActiveSanctions = await _context.UserSanctions
            .Where(s => s.UserId == command.UserId && s.SanctionType == command.Request.SanctionType && s.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var sanction in existingActiveSanctions)
        {
            sanction.IsActive = false;
            sanction.UpdatedAt = DateTime.UtcNow;
        }

        // 4. Calculate start and end date
        var now = DateTime.UtcNow;
        DateTime? endDate = command.Request.DurationDays.HasValue
            ? now.AddDays(command.Request.DurationDays.Value)
            : null;

        var newSanction = new UserSanction
        {
            UserId = command.UserId,
            StaffId = command.StaffId,
            SanctionType = command.Request.SanctionType,
            Reason = command.Request.Reason,
            DurationDays = command.Request.DurationDays,
            StartDate = now,
            EndDate = endDate,
            IsActive = true,
            ReportId = command.Request.ReportId,
            CreatedAt = now
        };

        _context.UserSanctions.Add(newSanction);
        await _context.SaveChangesAsync(cancellationToken);

        // 5. Update user status in Identity Service via REST API
        string newStatus = command.Request.SanctionType switch
        {
            "Suspend" => "Suspended",
            "Mute" => "Muted",
            _ => targetUser.Status
        };

        await _identityClient.UpdateUserStatusAsync(command.UserId, newStatus, cancellationToken);

        // 6. Publish event to Kafka
        await _kafkaProducer.PublishAsync("governance.user-sanction.applied", new UserSanctionAppliedEvent
        {
            UserSanctionId = newSanction.UserSanctionId,
            UserId = command.UserId,
            StaffId = command.StaffId,
            SanctionType = newSanction.SanctionType,
            Reason = newSanction.Reason,
            StartDate = newSanction.StartDate,
            EndDate = newSanction.EndDate,
            OccurredAt = now
        }, cancellationToken);

        return new UserSanctionDto
        {
            UserSanctionId = newSanction.UserSanctionId,
            UserId = newSanction.UserId,
            StaffId = newSanction.StaffId,
            SanctionType = newSanction.SanctionType,
            Reason = newSanction.Reason,
            DurationDays = newSanction.DurationDays,
            StartDate = newSanction.StartDate,
            EndDate = newSanction.EndDate,
            IsActive = newSanction.IsActive,
            ReportId = newSanction.ReportId,
            CreatedAt = newSanction.CreatedAt
        };
    }
}
