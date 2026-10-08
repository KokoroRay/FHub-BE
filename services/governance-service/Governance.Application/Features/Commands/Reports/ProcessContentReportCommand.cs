using Governance.Application.DTOs.Reports;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Domain.Exceptions;
using MediatR;

namespace Governance.Application.Features.Commands.Reports;

public sealed record ProcessContentReportCommand(
    long ReportId,
    long PerformedByStaffId,
    string Status,
    string? ResolutionNote = null,
    string? ActionType = null,
    string? ActionReason = null
) : IRequest<ContentReportDto>;

public sealed class ProcessContentReportCommandHandler(
    IContentReportRepository reportRepository,
    IGovernanceAccountRepository accountRepository,
    IAuditLogRepository auditLogRepository) : IRequestHandler<ProcessContentReportCommand, ContentReportDto>
{
    public async Task<ContentReportDto> Handle(ProcessContentReportCommand request, CancellationToken ct)
    {
        var report = await reportRepository.GetByIdAsync(request.ReportId, ct);
        if (report is null)
        {
            throw new NotFoundException(nameof(ContentReport), request.ReportId);
        }

        // Resolve or create GovernanceAccount for the reviewer staff member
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

        var normalizedStatus = request.Status.Trim().ToUpperInvariant();
        if (normalizedStatus != "RESOLVED" && normalizedStatus != "DISMISSED" && normalizedStatus != "ACTION_TAKEN")
        {
            normalizedStatus = "RESOLVED";
        }

        report.Status = normalizedStatus;
        report.ResolutionNote = request.ResolutionNote;
        report.ReviewedAt = DateTime.UtcNow;
        report.ReviewerGovernanceAccountId = reviewer.GovernanceAccountId;

        // Apply governance action if specified
        if (!string.IsNullOrWhiteSpace(request.ActionType) &&
            !request.ActionType.Equals("NONE", StringComparison.OrdinalIgnoreCase))
        {
            var action = new GovernanceAction
            {
                ContentReportId = report.ContentReportId,
                PerformedByGovernanceAccountId = reviewer.GovernanceAccountId,
                TargetType = report.TargetType,
                TargetId = report.TargetId,
                ActionType = request.ActionType.Trim().ToUpperInvariant(),
                Reason = request.ActionReason ?? request.ResolutionNote ?? "Resolved report",
                StartsAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };
            report.GovernanceActions.Add(action);
        }

        await reportRepository.UpdateAsync(report, ct);
        await reportRepository.SaveChangesAsync(ct);

        // Record Audit Log
        await auditLogRepository.AddAsync(new AuditLog
        {
            GovernanceAccountId = reviewer.GovernanceAccountId,
            ActionType = "PROCESS_REPORT",
            EntityType = "ContentReport",
            EntityId = report.ContentReportId,
            OldValues = null,
            NewValues = System.Text.Json.JsonSerializer.Serialize(new
            {
                status = report.Status,
                resolutionNote = report.ResolutionNote,
                actionType = request.ActionType
            }),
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
