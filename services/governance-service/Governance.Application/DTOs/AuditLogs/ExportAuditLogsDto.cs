namespace Governance.Application.DTOs.AuditLogs;

/// <summary>
/// Result DTO for system logs file export.
/// </summary>
public sealed class ExportAuditLogsDto
{
    public byte[] FileBytes { get; init; } = [];
    public string ContentType { get; init; } = string.Empty;
    public string FileName { get; init; } = string.Empty;
    public int RecordCount { get; init; }
}
