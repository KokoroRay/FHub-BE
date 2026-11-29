using FluentValidation;
using Governance.Application.Features.Queries.Reports;

namespace Governance.Application.Validators.Reports;

// Validator kiểm tra tham số phân trang khi truy vấn danh sách báo cáo nội dung.
public sealed class GetReportsQueryValidator : AbstractValidator<GetReportsQuery>
{
    public GetReportsQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1)
            .WithMessage("PageNumber must be greater than or equal to 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("PageSize must be between 1 and 100.");
    }
}
