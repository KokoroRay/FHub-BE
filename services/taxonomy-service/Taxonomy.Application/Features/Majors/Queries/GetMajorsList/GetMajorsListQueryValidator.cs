using FluentValidation;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorsList;

public class GetMajorsListQueryValidator : AbstractValidator<GetMajorsListQuery>
{
    public GetMajorsListQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("PageNumber must be at least 1.");

        RuleFor(x => x.PageSize)
            .GreaterThanOrEqualTo(1).WithMessage("PageSize must be at least 1.")
            .LessThanOrEqualTo(100).WithMessage("PageSize cannot exceed 100.");
    }
}
