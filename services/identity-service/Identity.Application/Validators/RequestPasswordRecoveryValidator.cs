using FluentValidation;
using Identity.Application.Features.Commands.Auth.RequestPasswordRecovery;

namespace Identity.Application.Validators;

// Validator kiểm tra địa chỉ email cho lệnh yêu cầu khôi phục mật khẩu.
public sealed class RequestPasswordRecoveryValidator : AbstractValidator<RequestPasswordRecoveryCommand>
{
    public RequestPasswordRecoveryValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.");
    }
}
