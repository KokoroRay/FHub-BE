using System;
using System.Linq;
using FluentValidation;
using Governance.Application.Features.Commands.Reports;

namespace Governance.Application.Validators.Reports;

// Validator kiểm tra trạng thái xử lý, ghi chú và hành động kiểm duyệt khi duyệt báo cáo nội dung.
public sealed class ProcessContentReportValidator : AbstractValidator<ProcessContentReportCommand>
{
    private static readonly string[] AllowedStatuses = ["ACCEPTED", "RESOLVED", "REJECTED", "ESCALATED"];
    private static readonly string[] AllowedActions = [
        "NONE",
        "HIDE_CONTENT",
        "UNHIDE_CONTENT",
        "LOCK_DISCUSSION",
        "UNLOCK_DISCUSSION",
        "WARN",
        "ESCALATE"
    ];

    public ProcessContentReportValidator()
    {
        RuleFor(x => x.ReportId)
            .GreaterThan(0)
            .WithMessage("ReportId must be a positive number.");

        RuleFor(x => x.PerformedByStaffId)
            .GreaterThan(0)
            .WithMessage("PerformedByStaffId must be a positive number.");

        RuleFor(x => x.Status)
            .NotEmpty()
            .WithMessage("Status is required.")
            .Must(s => AllowedStatuses.Contains(s.Trim().ToUpperInvariant()))
            .WithMessage($"Status must be one of: {string.Join(", ", AllowedStatuses)}.");

        RuleFor(x => x.ResolutionNote)
            .NotEmpty()
            .WithMessage("ResolutionNote is required when processing a report.")
            .MaximumLength(1000)
            .WithMessage("ResolutionNote must not exceed 1000 characters.");

        RuleFor(x => x.ActionType)
            .Must(a => string.IsNullOrWhiteSpace(a) || AllowedActions.Contains(a.Trim().ToUpperInvariant()))
            .WithMessage($"ActionType must be one of: {string.Join(", ", AllowedActions)}.")
            .When(x => !string.IsNullOrWhiteSpace(x.ActionType));

        RuleFor(x => x.ActionReason)
            .MaximumLength(1000)
            .WithMessage("ActionReason must not exceed 1000 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.ActionReason));

        RuleFor(x => x.ActionExpiresAt)
            .GreaterThan(DateTime.UtcNow)
            .WithMessage("ActionExpiresAt must be a future date and time.")
            .When(x => x.ActionExpiresAt.HasValue);
    }
}
