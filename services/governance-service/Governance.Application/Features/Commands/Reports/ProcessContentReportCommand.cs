using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Governance.Application.DTOs.Reports;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Commands.Reports;

// Lệnh xử lý báo cáo nội dung vi phạm, tùy chọn áp dụng hành động kiểm duyệt và ghi nhật ký kiểm toán.
public sealed record ProcessContentReportCommand(
    long ReportId,
    long PerformedByStaffId,
    string Status,
    string? ResolutionNote = null,
    string? ActionType = null,
    string? ActionReason = null,
    DateTime? ActionExpiresAt = null,
    string? IpAddress = null,
    string? UserAgent = null
) : IRequest<ContentReportDto>;

// Handler xử lý duyệt báo cáo vi phạm, thực thi biện pháp kiểm duyệt và lưu vết AuditLog.
public sealed class ProcessContentReportCommandHandler(
    IContentReportRepository reportRepository,
    IGovernanceAccountRepository accountRepository,
    IAuditLogRepository auditLogRepository) : IRequestHandler<ProcessContentReportCommand, ContentReportDto>
{
    public async Task<ContentReportDto> Handle(ProcessContentReportCommand request, CancellationToken ct)
    {
        // Bước 1: Tìm bản ghi báo cáo cần xử lý
        var report = await reportRepository.GetByIdAsync(request.ReportId, ct);
        if (report is null)
        {
            throw new NotFoundException(nameof(ContentReport), request.ReportId);
        }

        // Bước 2: Chuẩn hóa và kiểm tra hợp lệ trạng thái xử lý cùng ghi chú bắt buộc
        var rawStatus = request.Status?.Trim().ToUpperInvariant() ?? string.Empty;
        string normalizedStatus;
        if (rawStatus is "ACCEPTED" or "RESOLVED")
        {
            normalizedStatus = rawStatus;
        }
        else if (rawStatus is "REJECTED" or "DISMISSED")
        {
            normalizedStatus = "REJECTED";
        }
        else if (rawStatus is "ESCALATED")
        {
            normalizedStatus = "ESCALATED";
        }
        else
        {
            throw new GovernanceValidationException(new Dictionary<string, string[]>
            {
                { "Status", new[] { "Status must be ACCEPTED, RESOLVED, REJECTED, or ESCALATED." } }
            });
        }

        if (string.IsNullOrWhiteSpace(request.ResolutionNote))
        {
            throw new GovernanceValidationException(new Dictionary<string, string[]>
            {
                { "ResolutionNote", new[] { "Resolution note is mandatory when reviewing a content report." } }
            });
        }

        // Bước 3: Tìm hoặc tự động tạo GovernanceAccount cho nhân sự xét duyệt
        var reviewer = await accountRepository.GetByStaffIdAsync(request.PerformedByStaffId, ct);
        if (reviewer is null)
        {
            reviewer = new GovernanceAccount
            {
                StaffId = request.PerformedByStaffId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            await accountRepository.AddAsync(reviewer, ct);
            await accountRepository.SaveChangesAsync(ct);
        }

        // Chụp trạng thái cũ trước khi cập nhật để lưu vào nhật ký kiểm toán
        var oldValues = JsonSerializer.Serialize(new
        {
            status = report.Status,
            reviewerGovernanceAccountId = report.ReviewerGovernanceAccountId,
            resolutionNote = report.ResolutionNote,
            reviewedAt = report.ReviewedAt
        });

        // Bước 4: Cập nhật kết quả xét duyệt báo cáo
        report.Status = normalizedStatus;
        report.ResolutionNote = request.ResolutionNote.Trim();
        report.ReviewedAt = DateTime.UtcNow;
        report.ReviewerGovernanceAccountId = reviewer.GovernanceAccountId;

        // Bước 5: Áp dụng hành động kiểm duyệt lên nội dung mục tiêu nếu có chỉ định
        string? normalizedAction = null;
        if (!string.IsNullOrWhiteSpace(request.ActionType) &&
            !request.ActionType.Equals("NONE", StringComparison.OrdinalIgnoreCase))
        {
            normalizedAction = request.ActionType.Trim().ToUpperInvariant();

            await reportRepository.ApplyContentModerationActionAsync(
                report.TargetType,
                report.TargetId,
                normalizedAction,
                ct);

            var action = new GovernanceAction
            {
                ContentReportId = report.ContentReportId,
                PerformedByGovernanceAccountId = reviewer.GovernanceAccountId,
                TargetType = report.TargetType.ToUpperInvariant(),
                TargetId = report.TargetId,
                ActionType = normalizedAction,
                Reason = request.ActionReason ?? request.ResolutionNote ?? "Resolved report",
                StartsAt = DateTime.UtcNow,
                ExpiresAt = request.ActionExpiresAt,
                CreatedAt = DateTime.UtcNow
            };
            report.GovernanceActions.Add(action);
        }

        await reportRepository.UpdateAsync(report, ct);
        await reportRepository.SaveChangesAsync(ct);

        var newValues = JsonSerializer.Serialize(new
        {
            status = report.Status,
            reviewerGovernanceAccountId = report.ReviewerGovernanceAccountId,
            resolutionNote = report.ResolutionNote,
            actionType = normalizedAction,
            actionReason = request.ActionReason,
            actionExpiresAt = request.ActionExpiresAt,
            reviewedAt = report.ReviewedAt
        });

        // Bước 6: Ghi nhật ký kiểm toán thao tác xử lý báo cáo
        await auditLogRepository.AddAsync(new AuditLog
        {
            GovernanceAccountId = reviewer.GovernanceAccountId,
            ActionType = "PROCESS_REPORT",
            EntityType = "ContentReport",
            EntityId = report.ContentReportId,
            OldValues = oldValues,
            NewValues = newValues,
            IpAddress = request.IpAddress,
            UserAgent = request.UserAgent,
            CreatedAt = DateTime.UtcNow
        }, ct);

        return new ContentReportDto(
            report.ContentReportId,
            report.ReporterUserId,
            report.ReviewerGovernanceAccountId,
            report.TargetType,
            report.TargetId,
            report.ReasonCode,
            report.Description,
            report.EvidenceUrl,
            report.Status,
            report.ResolutionNote,
            report.SubmittedAt,
            report.ReviewedAt
        );
    }
}
