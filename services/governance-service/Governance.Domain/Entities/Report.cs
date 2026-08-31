using System;

namespace Governance.Domain.Entities;

public class Report
{
    public int ReportId { get; set; }
    public int ReporterId { get; set; }
    public int? ReportedUserId { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public int ContentId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
}
