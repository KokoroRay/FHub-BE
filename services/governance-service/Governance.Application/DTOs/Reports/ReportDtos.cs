using System;
using System.Collections.Generic;

namespace Governance.Application.DTOs.Reports;

public sealed record ContentReportDto(
    long ContentReportId,
    long ReporterUserId,
    long? ReviewerGovernanceAccountId,
    string TargetType,
    long TargetId,
    string ReasonCode,
    string? Description,
    string? EvidenceUrl,
    string Status,
    string? ResolutionNote,
    DateTime SubmittedAt,
    DateTime? ReviewedAt
)
{
    // Alias getters for backward compatibility
    public long ReporterAccountId => ReporterUserId;
    public long? ReviewerAccountId => ReviewerGovernanceAccountId;
}

public sealed record ReportedContentPreviewDto(
    string TargetType,
    long TargetId,
    long AuthorUserId,
    string? Title,
    string? Body,
    string? Status,
    bool IsDeleted,
    bool? AreCommentsLocked,
    DateTime CreatedAt
);

public sealed record ReportGovernanceActionDto(
    long GovernanceActionId,
    string ActionType,
    string Reason,
    long PerformedByGovernanceAccountId,
    DateTime StartsAt,
    DateTime? ExpiresAt,
    DateTime CreatedAt
);

public sealed record ContentReportDetailDto(
    long ContentReportId,
    long ReporterUserId,
    long? ReviewerGovernanceAccountId,
    string TargetType,
    long TargetId,
    string ReasonCode,
    string? Description,
    string? EvidenceUrl,
    string Status,
    string? ResolutionNote,
    DateTime SubmittedAt,
    DateTime? ReviewedAt,
    ReportedContentPreviewDto? ReportedContent,
    IReadOnlyList<ReportGovernanceActionDto> Actions
)
{
    public long ReporterAccountId => ReporterUserId;
    public long? ReviewerAccountId => ReviewerGovernanceAccountId;
}

public sealed record ReportPage(
    ContentReportDto[] Items,
    int TotalCount,
    int PageNumber,
    int PageSize
);

public sealed record CreateContentReportRequest(
    string TargetType,
    long TargetId,
    string ReasonCode,
    string? Description = null,
    string? EvidenceUrl = null
);

public sealed record ProcessReportRequest(
    string Status, // ACCEPTED | RESOLVED | REJECTED | ESCALATED
    string ResolutionNote,
    string? ActionType = null, // HIDE_CONTENT | UNHIDE_CONTENT | LOCK_DISCUSSION | UNLOCK_DISCUSSION | WARN | ESCALATE | NONE
    string? ActionReason = null,
    DateTime? ActionExpiresAt = null
);
