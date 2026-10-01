using FluentValidation;
using Identity.Application.Features.Commands.ProcessLegacyTwoFactor;

namespace Identity.Application.Validators;

public sealed class ProcessLegacyTwoFactorValidator : AbstractValidator<ProcessLegacyTwoFactorCommand>
{
    public ProcessLegacyTwoFactorValidator()
    {
        RuleFor(x => x.TwoFactorToken)
            .NotEmpty().WithMessage("Two-factor challenge token is required.");

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Verification code is required.")
            .Matches(@"^\d{6}$").WithMessage("Verification code must be exactly 6 digits.");
    }
}
