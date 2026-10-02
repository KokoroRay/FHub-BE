using MediatR;
using Governance.Application.DTOs;
using Governance.Domain.Exceptions;
using Governance.Domain.Interfaces;

namespace Governance.Application.Features.AuditLogs.Queries.GetAuditLogById;

public class GetAuditLogByIdQueryHandler : IRequestHandler<GetAuditLogByIdQuery, AuditLogDto>
{
    private readonly IAuditLogRepository _auditLogRepository;

    public GetAuditLogByIdQueryHandler(IAuditLogRepository auditLogRepository)
    {
        _auditLogRepository = auditLogRepository;
    }

    public async Task<AuditLogDto> Handle(GetAuditLogByIdQuery request, CancellationToken cancellationToken)
    {
        var log = await _auditLogRepository.GetByIdAsync(request.AuditLogId, cancellationToken);
        if (log == null)
        {
            throw new NotFoundException($"Audit log entry with ID {request.AuditLogId} not found.");
        }

        return new AuditLogDto
        {
            AuditLogId = log.AuditLogId,
            ActorAccountId = log.ActorAccountId,
            ActorRole = log.ActorAccount?.GovernanceRole,
            ActionType = log.ActionType,
            EntityType = log.EntityType,
            EntityId = log.EntityId,
            OldValues = log.OldValues,
            NewValues = log.NewValues,
            IpAddress = log.IpAddress,
            UserAgent = log.UserAgent,
            CreatedAt = log.CreatedAt
        };
    }
}
