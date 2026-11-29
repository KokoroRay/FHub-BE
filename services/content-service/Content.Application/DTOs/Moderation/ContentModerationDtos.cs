using System;
using System.Collections.Generic;

namespace Content.Application.DTOs.Moderation;

// Yêu cầu gửi nội dung sang hệ thống AI kiểm duyệt tự động.
public sealed record ContentScanRequest(
    string TargetType, // Loại nội dung: ARTICLE, QUESTION, COMMENT, MEDIA
    long TargetId,
    long AuthorUserId,
    string Title,
    string Content,
    string? ImageUrl = null
);

// Kết quả phân tích và kiểm duyệt nội dung từ hệ thống AI.
public sealed record ContentScanResult(
    bool IsViolation,
    string Severity, // Mức độ vi phạm: CLEAN, SUSPICIOUS, SEVERE
    double Confidence,
    string Action, // Hành động đề xuất: APPROVE, QUEUE_MODERATION, AUTO_REJECT
    string? ViolationReason,
    List<string> Categories,
    string? FastScanMatch = null
);

// Yêu cầu gửi khiếu nại cho nội dung bị cách ly/từ chối.
public sealed record SubmitAppealRequest(
    string TargetType,
    long TargetId,
    string AppealReason
);

// Yêu cầu duyệt hoặc từ chối nội dung từ kiểm duyệt viên (Operator).
public sealed record OperatorDecisionRequest(
    long ContentModerationId,
    string Decision, // Quyết định: APPROVE hoặc REJECT
    string? ReviewerNote = null
);

// Thông tin một nội dung đang bị cách ly để người dùng xem và khiếu nại.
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

// Thông tin một mục trong hàng đợi kiểm duyệt dành cho kiểm duyệt viên.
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
