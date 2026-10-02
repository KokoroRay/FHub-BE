using System.Text;
using System.Text.Json;
using AutoMapper;
using Governance.Application.DTOs.AuditLogs;
using Governance.Application.Interfaces;
using MediatR;

namespace Governance.Application.Features.Queries.AuditLogs;

/// <summary>
/// Query: Export system audit logs to CSV or JSON format.
/// </summary>
public sealed record ExportSystemLogsQuery(
    string Format = "csv",
    string? ActionType = null,
    string? EntityType = null,
    long? ActorAccountId = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    int MaxRecords = 1000) : IRequest<ExportAuditLogsDto>;

public sealed class ExportSystemLogsHandler
    : IRequestHandler<ExportSystemLogsQuery, ExportAuditLogsDto>
{
    private readonly IAuditLogRepository _repository;
    private readonly IMapper _mapper;

    public ExportSystemLogsHandler(IAuditLogRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<ExportAuditLogsDto> Handle(
        ExportSystemLogsQuery request,
        CancellationToken cancellationToken)
    {
        var parameters = new AuditLogExportParameters(
            request.ActionType,
            request.EntityType,
            request.ActorAccountId,
            request.FromUtc,
            request.ToUtc,
            request.MaxRecords);

        var logs = await _repository.GetForExportAsync(parameters, cancellationToken);
        var dtos = _mapper.Map<IReadOnlyList<AuditLogDetailDto>>(logs);

        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
        var isJson = string.Equals(request.Format, "json", StringComparison.OrdinalIgnoreCase);

        if (isJson)
        {
            var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(dtos, new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            return new ExportAuditLogsDto
            {
                FileBytes = jsonBytes,
                ContentType = "application/json; charset=utf-8",
                FileName = $"audit_logs_{timestamp}.json",
                RecordCount = dtos.Count
            };
        }

        // Default to CSV with RFC 4180 escaping & UTF-8 BOM for Microsoft Excel compatibility
        var sb = new StringBuilder();
        sb.AppendLine("AuditLogId,CreatedAt,ActorAccountId,ActorUserId,ActorRole,ActionType,EntityType,EntityId,IpAddress,OldValues,NewValues,UserAgent");

        foreach (var dto in dtos)
        {
            sb.Append(dto.AuditLogId).Append(',')
              .Append(dto.CreatedAt.ToString("o")).Append(',')
              .Append(dto.ActorAccountId?.ToString() ?? string.Empty).Append(',')
              .Append(dto.ActorUserId?.ToString() ?? string.Empty).Append(',')
              .Append(EscapeCsv(dto.ActorRole)).Append(',')
              .Append(EscapeCsv(dto.ActionType)).Append(',')
              .Append(EscapeCsv(dto.EntityType)).Append(',')
              .Append(dto.EntityId?.ToString() ?? string.Empty).Append(',')
              .Append(EscapeCsv(dto.IpAddress)).Append(',')
              .Append(EscapeCsv(dto.OldValues)).Append(',')
              .Append(EscapeCsv(dto.NewValues)).Append(',')
              .Append(EscapeCsv(dto.UserAgent))
              .AppendLine();
        }

        var preamble = Encoding.UTF8.GetPreamble(); // UTF-8 BOM (0xEF, 0xBB, 0xBF)
        var contentBytes = Encoding.UTF8.GetBytes(sb.ToString());
        var fullBytes = new byte[preamble.Length + contentBytes.Length];
        Buffer.BlockCopy(preamble, 0, fullBytes, 0, preamble.Length);
        Buffer.BlockCopy(contentBytes, 0, fullBytes, preamble.Length, contentBytes.Length);

        return new ExportAuditLogsDto
        {
            FileBytes = fullBytes,
            ContentType = "text/csv; charset=utf-8",
            FileName = $"audit_logs_{timestamp}.csv",
            RecordCount = dtos.Count
        };
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
        return value;
    }
}
