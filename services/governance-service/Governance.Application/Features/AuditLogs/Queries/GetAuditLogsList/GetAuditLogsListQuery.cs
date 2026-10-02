using MediatR;
using Governance.Application.DTOs;

namespace Governance.Application.Features.AuditLogs.Queries.GetAuditLogsList;

public record GetAuditLogsListQuery : IRequest<PagedResult<AuditLogDto>>
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public DateTime? FromDate { get; init; }
    public DateTime? ToDate { get; init; }
    public string? ActionType { get; init; }
    public string? EntityType { get; init; }
    public long? ActorAccountId { get; init; }
    public string? SearchTerm { get; init; }
}
