using System;
using System.Collections.Generic;

namespace Governance.Application.DTOs.Moderation;

// Dữ liệu yêu cầu phát cảnh báo cho người dùng.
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
    // Chuẩn hóa lý do cảnh báo từ Reason, WarningMessage hoặc WarningType.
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

// Dữ liệu yêu cầu thực hiện thao tác kiểm duyệt nội dung (ghim, khóa bình luận, xóa).
public sealed record ModerationActionRequest(
    string? Reason = null
);

// DTO phản hồi kết quả thao tác kiểm duyệt nội dung hoặc phát cảnh báo.
public sealed record ModerationActionResponseDto(
    bool Success,
    string Message,
    long TargetId,
    string TargetType,
    string ActionType,
    DateTime Timestamp
);

// DTO tóm tắt một nội dung cộng đồng (câu hỏi hoặc bài viết) trong danh sách kiểm duyệt.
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

// DTO chi tiết nội dung cộng đồng kèm báo cáo liên quan và lịch sử kiểm duyệt.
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

// DTO tóm tắt báo cáo vi phạm liên quan đến một nội dung cộng đồng.
public sealed record CommunityReportSummaryDto(
    long ContentReportId,
    long ReporterUserId,
    string ReasonCode,
    string? Description,
    string Status,
    DateTime SubmittedAt
);

// DTO tóm tắt hành động kiểm duyệt đã thực hiện trên nội dung cộng đồng.
public sealed record CommunityActionSummaryDto(
    long GovernanceActionId,
    string ActionType,
    string Reason,
    long PerformedByGovernanceAccountId,
    DateTime CreatedAt
);
