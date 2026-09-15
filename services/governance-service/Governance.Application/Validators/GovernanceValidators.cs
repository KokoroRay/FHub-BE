using FluentValidation;
using Governance.Application.DTOs.SystemAlerts;
using Governance.Application.DTOs.UserManagement;
using Governance.Application.DTOs.Verifications;
using Governance.Domain.Enums;

namespace Governance.Application.Validators;

public class ApplySanctionValidator : AbstractValidator<ApplySanctionRequest>
{
    public ApplySanctionValidator()
    {
        RuleFor(x => x.SanctionType)
            .NotEmpty().WithMessage("SanctionType is required.")
            .Must(SanctionType.IsValid).WithMessage("SanctionType must be Mute, Suspend, or Warn.");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Reason is required.")
            .MaximumLength(500).WithMessage("Reason must not exceed 500 characters.");

        RuleFor(x => x.DurationDays)
            .GreaterThan(0).When(x => x.DurationDays.HasValue)
            .WithMessage("DurationDays must be greater than 0 if specified.");
    }
}

public class ProcessVerificationValidator : AbstractValidator<ProcessVerificationRequest>
{
    public ProcessVerificationValidator()
    {
        RuleFor(x => x.Action)
            .NotEmpty().WithMessage("Action is required.")
            .Must(a => a is "Approve" or "Reject")
            .WithMessage("Action must be either Approve or Reject.");

        RuleFor(x => x.ReviewerNotes)
            .MaximumLength(500).WithMessage("ReviewerNotes must not exceed 500 characters.");
    }
}

public class WipeUserDataValidator : AbstractValidator<WipeUserDataRequest>
{
    public WipeUserDataValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Reason for wiping user data is mandatory.")
            .MaximumLength(500).WithMessage("Reason must not exceed 500 characters.");

        RuleFor(x => x.AdminPasswordConfirmation)
            .NotEmpty().WithMessage("Admin confirmation is required for GDPR Wipe action.");
    }
}

public class CreateSystemAlertValidator : AbstractValidator<CreateSystemAlertRequest>
{
    public CreateSystemAlertValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(200).WithMessage("Title must not exceed 200 characters.");

        RuleFor(x => x.Message)
            .NotEmpty().WithMessage("Message is required.")
            .MaximumLength(2000).WithMessage("Message must not exceed 2000 characters.");

        RuleFor(x => x.Severity)
            .NotEmpty().WithMessage("Severity is required.")
            .Must(AlertSeverity.IsValid).WithMessage("Severity must be Info, Warning, Critical, or Maintenance.");

        RuleFor(x => x.BannerColor)
            .NotEmpty().WithMessage("BannerColor is required.")
            .MaximumLength(30).WithMessage("BannerColor must not exceed 30 characters.");

        RuleFor(x => x.TargetAudience)
            .NotEmpty().WithMessage("TargetAudience is required.")
            .MaximumLength(50).WithMessage("TargetAudience must not exceed 50 characters.");

        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime ?? System.DateTime.UtcNow)
            .When(x => x.EndTime.HasValue)
            .WithMessage("EndTime must be after StartTime.");
    }
}
