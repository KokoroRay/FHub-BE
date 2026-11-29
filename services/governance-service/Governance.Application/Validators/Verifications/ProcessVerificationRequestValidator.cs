using FluentValidation;
using Governance.Application.Features.Commands.Verifications;

namespace Governance.Application.Validators.Verifications;

// Validator kiểm tra dữ liệu đầu vào khi quản trị viên duyệt hoặc từ chối yêu cầu xác minh thủ công.
public sealed class ProcessVerificationRequestValidator : AbstractValidator<ProcessVerificationRequestCommand>
{
    private static readonly string[] AllowedStatuses = ["APPROVED", "REJECTED"];

    public ProcessVerificationRequestValidator()
    {
        RuleFor(x => x.ManualVerificationRequestId)
            .GreaterThan(0)
            .WithMessage("ManualVerificationRequestId must be a positive number.");

        RuleFor(x => x.ReviewerAccountId)
            .GreaterThan(0)
            .WithMessage("ReviewerAccountId must be a positive number.");

        RuleFor(x => x.Status)
            .NotEmpty()
            .WithMessage("Status is required.")
            .Must(s => AllowedStatuses.Contains(s, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"Status must be one of: {string.Join(", ", AllowedStatuses)}.");

        RuleFor(x => x.ReviewNote)
            .MaximumLength(1000)
            .When(x => x.ReviewNote is not null)
            .WithMessage("ReviewNote must not exceed 1000 characters.");
    }
}
