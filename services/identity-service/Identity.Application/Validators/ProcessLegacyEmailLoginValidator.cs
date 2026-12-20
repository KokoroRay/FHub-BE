using FluentValidation;
using Identity.Application.Features.Commands.Auth.ProcessLegacyEmailLogin;

namespace Identity.Application.Validators;

// Validator kiểm tra định dạng email và độ dài mật khẩu cho lệnh đăng nhập bằng email.
public sealed class ProcessLegacyEmailLoginValidator : AbstractValidator<ProcessLegacyEmailLoginCommand>
{
    public ProcessLegacyEmailLoginValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.")
            .MaximumLength(255).WithMessage("Email must not exceed 255 characters.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(6).WithMessage("Password must be at least 6 characters.");
    }
}
