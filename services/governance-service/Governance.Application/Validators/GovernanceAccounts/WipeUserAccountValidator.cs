using FluentValidation;
using Governance.Application.Features.Commands.GovernanceAccounts;

namespace Governance.Application.Validators.GovernanceAccounts;

// Validator kiểm tra dữ liệu bắt buộc khi thực hiện xóa dữ liệu/vô hiệu hóa vĩnh viễn tài khoản.
public sealed class WipeUserAccountValidator : AbstractValidator<WipeUserAccountCommand>
{
    public WipeUserAccountValidator()
    {
        RuleFor(x => x.TargetAccountId)
            .GreaterThan(0)
            .WithMessage("TargetAccountId must be a positive number.");

        RuleFor(x => x.PerformedByAccountId)
            .GreaterThan(0)
            .WithMessage("PerformedByAccountId must be a positive number.");

        RuleFor(x => x.Reason)
            .NotEmpty()
            .WithMessage("Reason is required for a wipe action.")
            .MinimumLength(5)
            .WithMessage("Reason must be at least 5 characters.")
            .MaximumLength(1000)
            .WithMessage("Reason must not exceed 1000 characters.");
    }
}
