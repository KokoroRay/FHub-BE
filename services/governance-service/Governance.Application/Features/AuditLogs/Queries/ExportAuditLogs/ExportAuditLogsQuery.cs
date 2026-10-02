using MediatR;
using Governance.Application.DTOs;

namespace Governance.Application.Features.AuditLogs.Queries.ExportAuditLogs;

public record ExportAuditLogsQuery : IRequest<ExportAuditLogFileDto>
{
    public DateTime? FromDate { get; init; }
    public DateTime? ToDate { get; init; }
    public string? ActionType { get; init; }
    public string? EntityType { get; init; }
    public long? ActorAccountId { get; init; }
    public string? SearchTerm { get; init; }
    public string Format { get; init; } = "csv";
    public int MaxRecords { get; init; } = 1000;
}
