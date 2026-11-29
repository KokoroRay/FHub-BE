using FluentValidation;
using Governance.Application.Features.Queries.AuditLogs;

namespace Governance.Application.Validators.AuditLogs;

// Validator kiểm tra tham số phân trang và khoảng thời gian khi truy vấn danh sách nhật ký kiểm toán.
public sealed class GetAuditLogsListValidator : AbstractValidator<GetAuditLogsListQuery>
{
    public GetAuditLogsListValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1)
            .WithMessage("PageNumber must be greater than or equal to 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("PageSize must be between 1 and 100.");

        RuleFor(x => x)
            .Must(x => !x.FromUtc.HasValue || !x.ToUtc.HasValue || x.FromUtc <= x.ToUtc)
            .WithMessage("FromUtc must not be greater than ToUtc.");
    }
}
