using System;

namespace Governance.Domain.Entities;

public class ModerationRecord
{
    public int ModerationRecordId { get; set; }
    public int ReportId { get; set; }
    public int ModeratorId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual Report? Report { get; set; }
}
