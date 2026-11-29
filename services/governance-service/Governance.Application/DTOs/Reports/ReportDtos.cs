using System;
using System.Collections.Generic;

namespace Governance.Application.DTOs.Reports;

// DTO tóm tắt một báo cáo nội dung vi phạm.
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
    // Thuộc tính bí danh để tương thích ngược với client cũ
    public long ReporterAccountId => ReporterUserId;
    public long? ReviewerAccountId => ReviewerGovernanceAccountId;
}

// DTO xem trước nội dung bị báo cáo (bài viết, câu hỏi, bình luận).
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

// DTO tóm tắt hành động quản trị gắn với báo cáo vi phạm.
public sealed record ReportGovernanceActionDto(
    long GovernanceActionId,
    string ActionType,
    string Reason,
    long PerformedByGovernanceAccountId,
    DateTime StartsAt,
    DateTime? ExpiresAt,
    DateTime CreatedAt
);

// DTO chi tiết báo cáo vi phạm kèm bản xem trước nội dung và danh sách hành động đã xử lý.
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

// DTO phân trang danh sách báo cáo nội dung.
public sealed record ReportPage(
    ContentReportDto[] Items,
    int TotalCount,
    int PageNumber,
    int PageSize
);

// Dữ liệu yêu cầu tạo mới báo cáo nội dung vi phạm.
public sealed record CreateContentReportRequest(
    string TargetType,
    long TargetId,
    string ReasonCode,
    string? Description = null,
    string? EvidenceUrl = null
);

// Dữ liệu yêu cầu xử lý báo cáo nội dung kèm hành động kiểm duyệt tùy chọn.
public sealed record ProcessReportRequest(
    string Status, // ACCEPTED | RESOLVED | REJECTED | ESCALATED
    string ResolutionNote,
    string? ActionType = null, // HIDE_CONTENT | UNHIDE_CONTENT | LOCK_DISCUSSION | UNLOCK_DISCUSSION | WARN | ESCALATE | NONE
    string? ActionReason = null,
    DateTime? ActionExpiresAt = null
);
