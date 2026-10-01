using FluentValidation;
using Identity.Application.Features.Commands.RequestPasswordRecovery;

namespace Identity.Application.Validators;

public sealed class RequestPasswordRecoveryValidator : AbstractValidator<RequestPasswordRecoveryCommand>
{
    public RequestPasswordRecoveryValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.");
    }
}
