namespace Governance.Application.DTOs;

public class ExportAuditLogFileDto
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public byte[] FileContents { get; set; } = Array.Empty<byte>();
}
