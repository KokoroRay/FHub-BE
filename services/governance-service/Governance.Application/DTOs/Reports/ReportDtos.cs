namespace Governance.Application.DTOs.Reports;

public sealed record ContentReportDto(
    long ContentReportId,
    long ReporterAccountId,
    long? ReviewerAccountId,
    string TargetType,
    long TargetId,
    string ReasonCode,
    string? Description,
    string? EvidenceUrl,
    string Status,
    string? ResolutionNote,
    DateTime SubmittedAt,
    DateTime? ReviewedAt
);

public sealed record ReportPage(
    ContentReportDto[] Items,
    int TotalCount,
    int PageNumber,
    int PageSize
);

public sealed record ProcessReportRequest(
    string Status, // RESOLVED | DISMISSED | ACTION_TAKEN
    string? ResolutionNote = null,
    string? ActionType = null, // WARN | HIDE_CONTENT | LOCK_DISCUSSION | PIN_CONTENT
    string? ActionReason = null
);
