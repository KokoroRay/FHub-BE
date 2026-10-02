using MediatR;
using Governance.Application.DTOs;

namespace Governance.Application.Features.AuditLogs.Queries.GetAuditLogById;

public record GetAuditLogByIdQuery(long AuditLogId) : IRequest<AuditLogDto>;
