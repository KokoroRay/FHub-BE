using MediatR;
using System.Text;
using System.Text.Json;
using Governance.Application.DTOs;
using Governance.Domain.Interfaces;

namespace Governance.Application.Features.AuditLogs.Queries.ExportAuditLogs;

public class ExportAuditLogsQueryHandler : IRequestHandler<ExportAuditLogsQuery, ExportAuditLogFileDto>
{
    private readonly IAuditLogRepository _auditLogRepository;

    public ExportAuditLogsQueryHandler(IAuditLogRepository auditLogRepository)
    {
        _auditLogRepository = auditLogRepository;
    }

    public async Task<ExportAuditLogFileDto> Handle(ExportAuditLogsQuery request, CancellationToken cancellationToken)
    {
        var logs = await _auditLogRepository.GetExportListAsync(
            request.FromDate,
            request.ToDate,
            request.ActionType,
            request.EntityType,
            request.ActorAccountId,
            request.SearchTerm,
            request.MaxRecords,
            cancellationToken);

        var format = request.Format.Trim().ToLower();

        if (format == "json")
        {
            var dtos = logs.Select(l => new AuditLogDto
            {
                AuditLogId = l.AuditLogId,
                ActorAccountId = l.ActorAccountId,
                ActorRole = l.ActorAccount?.GovernanceRole,
                ActionType = l.ActionType,
                EntityType = l.EntityType,
                EntityId = l.EntityId,
                OldValues = l.OldValues,
                NewValues = l.NewValues,
                IpAddress = l.IpAddress,
                UserAgent = l.UserAgent,
                CreatedAt = l.CreatedAt
            });

            var jsonString = JsonSerializer.Serialize(dtos, new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            return new ExportAuditLogFileDto
            {
                FileName = $"audit_logs_export_{DateTime.UtcNow:yyyyMMdd_HHmmss}.json",
                ContentType = "application/json",
                FileContents = Encoding.UTF8.GetBytes(jsonString)
            };
        }
        else
        {
            // Default: CSV format
            var sb = new StringBuilder();
            sb.AppendLine("AuditLogId,ActorAccountId,ActorRole,ActionType,EntityType,EntityId,OldValues,NewValues,IpAddress,UserAgent,CreatedAt");

            foreach (var log in logs)
            {
                var line = string.Join(",",
                    log.AuditLogId,
                    log.ActorAccountId?.ToString() ?? "",
                    EscapeCsvField(log.ActorAccount?.GovernanceRole),
                    EscapeCsvField(log.ActionType),
                    EscapeCsvField(log.EntityType),
                    log.EntityId?.ToString() ?? "",
                    EscapeCsvField(log.OldValues),
                    EscapeCsvField(log.NewValues),
                    EscapeCsvField(log.IpAddress),
                    EscapeCsvField(log.UserAgent),
                    log.CreatedAt.ToString("o"));

                sb.AppendLine(line);
            }

            return new ExportAuditLogFileDto
            {
                FileName = $"audit_logs_export_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv",
                ContentType = "text/csv",
                FileContents = Encoding.UTF8.GetBytes(sb.ToString())
            };
        }
    }

    private static string EscapeCsvField(string? field)
    {
        if (string.IsNullOrEmpty(field)) return "";
        if (field.Contains(',') || field.Contains('"') || field.Contains('\n') || field.Contains('\r'))
        {
            return $"\"{field.Replace("\"", "\"\"")}\"";
        }
        return field;
    }
}
