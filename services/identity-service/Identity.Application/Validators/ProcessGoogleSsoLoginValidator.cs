using FluentValidation;
using Identity.Application.Features.Commands.Auth.ProcessGoogleSsoLogin;

namespace Identity.Application.Validators;

// Validator kiểm tra Google ID token đầu vào cho lệnh đăng nhập Google SSO.
public sealed class ProcessGoogleSsoLoginValidator : AbstractValidator<ProcessGoogleSsoLoginCommand>
{
    public ProcessGoogleSsoLoginValidator()
    {
        RuleFor(x => x.IdToken)
            .NotEmpty().WithMessage("Google ID token is required.");
    }
}
