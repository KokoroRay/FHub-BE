using FluentValidation;
using Governance.Application.Features.Commands.GovernanceAccounts;

namespace Governance.Application.Validators.GovernanceAccounts;

// Validator kiểm tra dữ liệu đầu vào khi áp dụng hành động quản trị (SUSPEND, MUTE, WARN).
public sealed class CreateGovernanceActionValidator : AbstractValidator<CreateGovernanceActionCommand>
{
    private static readonly string[] AllowedTypes = ["SUSPEND", "MUTE", "WARN"];

    public CreateGovernanceActionValidator()
    {
        RuleFor(x => x.TargetAccountId)
            .GreaterThan(0)
            .WithMessage("TargetAccountId must be a positive number.");

        RuleFor(x => x.PerformedByAccountId)
            .GreaterThan(0)
            .WithMessage("PerformedByAccountId must be a positive number.");

        RuleFor(x => x.ActionType)
            .NotEmpty()
            .WithMessage("ActionType is required.")
            .Must(t => AllowedTypes.Contains(t, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"ActionType must be one of: {string.Join(", ", AllowedTypes)}.");

        RuleFor(x => x.Reason)
            .NotEmpty()
            .WithMessage("Reason is required for audit purposes.")
            .MaximumLength(1000)
            .WithMessage("Reason must not exceed 1000 characters.");

        RuleFor(x => x.ExpiresAt)
            .GreaterThan(DateTime.UtcNow)
            .When(x => x.ExpiresAt.HasValue)
            .WithMessage("ExpiresAt must be a future date and time.");
    }
}
