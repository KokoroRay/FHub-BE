using FluentValidation;
using Identity.Application.Features.Commands.Auth.ProcessLogoutSession;

namespace Identity.Application.Validators;

// Validator kiểm tra UserId và điều kiện đăng xuất (tất cả thiết bị, SessionId hoặc RefreshToken).
public sealed class ProcessLogoutSessionValidator : AbstractValidator<ProcessLogoutSessionCommand>
{
    public ProcessLogoutSessionValidator()
    {
        RuleFor(x => x.CurrentUserId)
            .GreaterThan(0).WithMessage("A valid user ID is required.");

        RuleFor(x => x)
            .Must(x => x.LogoutAllDevices || (x.SessionId.HasValue && x.SessionId.Value > 0) || !string.IsNullOrWhiteSpace(x.RefreshToken))
            .WithMessage("Either LogoutAllDevices must be true, or a valid SessionId or RefreshToken must be provided.");
    }
}
