namespace Governance.Application.DTOs.AuditLogs;

// DTO kết quả xuất tệp nhật ký kiểm toán hệ thống.
public sealed class ExportAuditLogsDto
{
    public byte[] FileBytes { get; init; } = [];
    public string ContentType { get; init; } = string.Empty;
    public string FileName { get; init; } = string.Empty;
    public int RecordCount { get; init; }
}
