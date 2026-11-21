using System;
using System.Collections.Generic;

namespace Content.Application.DTOs.Moderation;

public sealed record ContentScanRequest(
    string TargetType, // ARTICLE, QUESTION, COMMENT, MEDIA
    long TargetId,
    long AuthorUserId,
    string Title,
    string Content,
    string? ImageUrl = null
);

public sealed record ContentScanResult(
    bool IsViolation,
    string Severity, // CLEAN, SUSPICIOUS, SEVERE
    double Confidence,
    string Action, // APPROVE, QUEUE_MODERATION, AUTO_REJECT
    string? ViolationReason,
    List<string> Categories,
    string? FastScanMatch = null
);

public sealed record SubmitAppealRequest(
    string TargetType,
    long TargetId,
    string AppealReason
);

public sealed record OperatorDecisionRequest(
    long ContentModerationId,
    string Decision, // APPROVE or REJECT
    string? ReviewerNote = null
);

public sealed record QuarantinedItemDto(
    long ContentModerationId,
    string TargetType,
    long TargetId,
    long AuthorUserId,
    string TargetTitle,
    string? TargetContentExcerpt,
    string Status,
    string Severity,
    string? ViolationReason,
    int RejectCount,
    DateTime? QuarantinedAt,
    DateTime? CanAppealUntil,
    double RemainingHours,
    string? AppealReason,
    DateTime? AppealedAt,
    DateTime CreatedAt
);

public sealed record ModerationQueueItemDto(
    long ContentModerationId,
    string TargetType,
    long TargetId,
    long AuthorUserId,
    string TargetTitle,
    string? TargetContentExcerpt,
    string Status,
    string Severity,
    double Confidence,
    string? ViolationReason,
    string? Categories,
    int RejectCount,
    string? AppealReason,
    DateTime? AppealedAt,
    DateTime? CanAppealUntil,
    DateTime CreatedAt,
    DateTime? ReviewedAt = null,
    long? ReviewedByStaffId = null,
    string? ReviewerDecision = null,
    string? ReviewerNote = null
);
