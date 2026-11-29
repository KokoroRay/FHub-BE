using FluentValidation;
using Governance.Application.Features.Queries.GovernanceAccounts;

namespace Governance.Application.Validators.GovernanceAccounts;

// Validator kiểm tra tham số phân trang và bộ lọc vai trò khi lấy danh sách tài khoản quản trị.
public sealed class GetGovernanceAccountsListValidator : AbstractValidator<GetGovernanceAccountsListQuery>
{
    private static readonly string[] ValidRoles = ["USER", "MODERATOR", "ADMIN", "SUPER_ADMIN"];

    public GetGovernanceAccountsListValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1)
            .WithMessage("PageNumber must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("PageSize must be between 1 and 100.");

        RuleFor(x => x.GovernanceRole)
            .Must(r => r == null || ValidRoles.Contains(r, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"GovernanceRole must be one of: {string.Join(", ", ValidRoles)}.");
    }
}
