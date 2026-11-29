using FluentValidation;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorsList;

// Validator kiểm tra tham số phân trang cho GetMajorsListQuery
public class GetMajorsListQueryValidator : AbstractValidator<GetMajorsListQuery>
{
    public GetMajorsListQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("PageNumber must be greater than or equal to 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");
    }
}
