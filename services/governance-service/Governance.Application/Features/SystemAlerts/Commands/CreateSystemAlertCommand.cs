using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Governance.Application.DTOs.SystemAlerts;
using Governance.Application.Interfaces;
using Governance.Application.Interfaces.Messaging;
using Governance.Domain.Entities;
using Governance.Domain.Events;

namespace Governance.Application.Features.SystemAlerts.Commands;

public record CreateSystemAlertCommand(
    int StaffId,
    CreateSystemAlertRequest Request
) : IRequest<SystemAlertDto>;

public class CreateSystemAlertCommandHandler : IRequestHandler<CreateSystemAlertCommand, SystemAlertDto>
{
    private readonly IGovernanceDbContext _context;
    private readonly IKafkaEventProducer _kafkaProducer;

    public CreateSystemAlertCommandHandler(
        IGovernanceDbContext context,
        IKafkaEventProducer kafkaProducer)
    {
        _context = context;
        _kafkaProducer = kafkaProducer;
    }

    public async Task<SystemAlertDto> Handle(CreateSystemAlertCommand command, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var startTime = command.Request.StartTime ?? now;

        var alert = new SystemAlert
        {
            Title = command.Request.Title,
            Message = command.Request.Message,
            Severity = command.Request.Severity,
            BannerColor = command.Request.BannerColor,
            TargetAudience = command.Request.TargetAudience,
            IsActive = true,
            StartTime = startTime,
            EndTime = command.Request.EndTime,
            CreatedByStaffId = command.StaffId,
            CreatedAt = now
        };

        _context.SystemAlerts.Add(alert);
        await _context.SaveChangesAsync(cancellationToken);

        // Broadcast event to Kafka
        await _kafkaProducer.PublishAsync("governance.system-alert.broadcasted", new SystemAlertBroadcastedEvent
        {
            SystemAlertId = alert.SystemAlertId,
            Title = alert.Title,
            Message = alert.Message,
            Severity = alert.Severity,
            BannerColor = alert.BannerColor,
            TargetAudience = alert.TargetAudience,
            StartTime = alert.StartTime,
            EndTime = alert.EndTime,
            OccurredAt = now
        }, cancellationToken);

        return new SystemAlertDto
        {
            SystemAlertId = alert.SystemAlertId,
            Title = alert.Title,
            Message = alert.Message,
            Severity = alert.Severity,
            BannerColor = alert.BannerColor,
            TargetAudience = alert.TargetAudience,
            IsActive = alert.IsActive,
            StartTime = alert.StartTime,
            EndTime = alert.EndTime,
            CreatedByStaffId = alert.CreatedByStaffId,
            CreatedAt = alert.CreatedAt
        };
    }
}
