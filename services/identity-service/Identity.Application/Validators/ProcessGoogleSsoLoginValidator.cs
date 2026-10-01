using FluentValidation;
using Identity.Application.Features.Commands.ProcessGoogleSsoLogin;

namespace Identity.Application.Validators;

public sealed class ProcessGoogleSsoLoginValidator : AbstractValidator<ProcessGoogleSsoLoginCommand>
{
    public ProcessGoogleSsoLoginValidator()
    {
        RuleFor(x => x.IdToken)
            .NotEmpty().WithMessage("Google ID token is required.");
    }
}
