using System;
using System.Collections.Generic;

namespace Governance.Application.DTOs.Moderation;

public sealed record IssueWarningRequest(
    long TargetUserId = 0,
    string? Reason = null,
    string? WarningMessage = null,
    string? WarningType = null,
    long? RelatedEntityId = null,
    string? RelatedEntityType = null,
    DateTime? ExpiresAt = null
)
{
    public string ResolvedReason
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Reason))
                return Reason.Trim();

            if (!string.IsNullOrWhiteSpace(WarningMessage))
            {
                return !string.IsNullOrWhiteSpace(WarningType)
                    ? $"[{WarningType.Trim()}] {WarningMessage.Trim()}"
                    : WarningMessage.Trim();
            }

            return !string.IsNullOrWhiteSpace(WarningType)
                ? $"Warning issued: {WarningType.Trim()}"
                : string.Empty;
        }
    }
};

public sealed record ModerationActionRequest(
    string? Reason = null
);

public sealed record ModerationActionResponseDto(
    bool Success,
    string Message,
    long TargetId,
    string TargetType,
    string ActionType,
    DateTime Timestamp
);

public sealed record CommunityContentItemDto(
    long Id,
    string ContentType, // QUESTION | ARTICLE
    string Title,
    string? SummaryOrBody,
    long AuthorUserId,
    string? AuthorName,
    long? CourseNodeId,
    bool IsPinned,
    bool AreCommentsLocked,
    string Status,
    int ReportCount,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public sealed record CommunityContentDetailDto(
    long Id,
    string ContentType,
    string Title,
    string Body,
    long AuthorUserId,
    string? AuthorName,
    long? CourseNodeId,
    bool IsPinned,
    bool AreCommentsLocked,
    string Status,
    int ViewCount,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    List<CommunityReportSummaryDto> RelatedReports,
    List<CommunityActionSummaryDto> ActionHistory
);

public sealed record CommunityReportSummaryDto(
    long ContentReportId,
    long ReporterUserId,
    string ReasonCode,
    string? Description,
    string Status,
    DateTime SubmittedAt
);

public sealed record CommunityActionSummaryDto(
    long GovernanceActionId,
    string ActionType,
    string Reason,
    long PerformedByGovernanceAccountId,
    DateTime CreatedAt
);
