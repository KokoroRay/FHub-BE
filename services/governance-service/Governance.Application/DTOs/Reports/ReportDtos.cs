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
