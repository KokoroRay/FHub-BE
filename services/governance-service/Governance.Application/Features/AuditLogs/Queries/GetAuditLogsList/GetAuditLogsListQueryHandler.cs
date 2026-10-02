using MediatR;
using Governance.Application.DTOs;
using Governance.Domain.Interfaces;

namespace Governance.Application.Features.AuditLogs.Queries.GetAuditLogsList;

public class GetAuditLogsListQueryHandler : IRequestHandler<GetAuditLogsListQuery, PagedResult<AuditLogDto>>
{
    private readonly IAuditLogRepository _auditLogRepository;

    public GetAuditLogsListQueryHandler(IAuditLogRepository auditLogRepository)
    {
        _auditLogRepository = auditLogRepository;
    }

    public async Task<PagedResult<AuditLogDto>> Handle(GetAuditLogsListQuery request, CancellationToken cancellationToken)
    {
        var (items, totalCount) = await _auditLogRepository.GetPagedListAsync(
            request.PageNumber,
            request.PageSize,
            request.FromDate,
            request.ToDate,
            request.ActionType,
            request.EntityType,
            request.ActorAccountId,
            request.SearchTerm,
            cancellationToken);

        var dtos = items.Select(log => new AuditLogDto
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
        });

        return new PagedResult<AuditLogDto>(dtos, totalCount, request.PageNumber, request.PageSize);
    }
}
