using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Governance.Application.DTOs.Reports;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Commands.Reports;

// Lệnh tạo mới báo cáo nội dung vi phạm từ người dùng.
public sealed record CreateContentReportCommand(
    long ReporterUserId,
    string TargetType,
    long TargetId,
    string ReasonCode,
    string? Description = null,
    string? EvidenceUrl = null
) : IRequest<ContentReportDto>;

// Handler kiểm tra hợp lệ dữ liệu báo cáo và lưu bản ghi ContentReport ở trạng thái PENDING.
public sealed class CreateContentReportCommandHandler(
    IContentReportRepository reportRepository) : IRequestHandler<CreateContentReportCommand, ContentReportDto>
{
    private static readonly HashSet<string> AllowedTargetTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "QUESTION", "DISCUSSION", "ARTICLE", "ANSWER", "COMMENT", "WORKFLOW", "STUDY_MATERIAL", "REVIEW", "OTHER"
    };

    public async Task<ContentReportDto> Handle(CreateContentReportCommand request, CancellationToken ct)
    {
        // Bước 1: Kiểm tra hợp lệ loại đối tượng, mã đối tượng, mã lý do và mô tả
        var errors = new Dictionary<string, string[]>();

        var targetType = request.TargetType?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!AllowedTargetTypes.Contains(targetType))
        {
            errors["TargetType"] = new[] { "Invalid TargetType. Supported values: QUESTION, DISCUSSION, ARTICLE, ANSWER, COMMENT, WORKFLOW, STUDY_MATERIAL, REVIEW, OTHER." };
        }

        if (request.TargetId <= 0)
        {
            errors["TargetId"] = new[] { "TargetId must be a positive integer." };
        }

        var reasonCode = request.ReasonCode?.Trim().ToUpperInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(reasonCode) || reasonCode.Length > 100)
        {
            errors["ReasonCode"] = new[] { "ReasonCode is required and must be at most 100 characters." };
        }

        if (!string.IsNullOrEmpty(request.Description) && request.Description.Length > 2000)
        {
            errors["Description"] = new[] { "Description must be at most 2000 characters." };
        }

        if (errors.Count > 0)
        {
            throw new GovernanceValidationException(errors);
        }

        // Bước 2: Khởi tạo bản ghi báo cáo với trạng thái PENDING và lưu xuống CSDL
        var report = new ContentReport
        {
            ReporterUserId = request.ReporterUserId,
            TargetType = targetType,
            TargetId = request.TargetId,
            ReasonCode = reasonCode,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            EvidenceUrl = string.IsNullOrWhiteSpace(request.EvidenceUrl) ? null : request.EvidenceUrl.Trim(),
            Status = "PENDING",
            SubmittedAt = DateTime.UtcNow,
        };

        await reportRepository.AddAsync(report, ct);
        await reportRepository.SaveChangesAsync(ct);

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
