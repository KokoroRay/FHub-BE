using FluentValidation;

namespace Taxonomy.Application.Features.Campuses.Queries.GetCampusById;

public class GetCampusByIdQueryValidator : AbstractValidator<GetCampusByIdQuery>
{
    public GetCampusByIdQueryValidator()
    {
        RuleFor(x => x.CampusId)
            .GreaterThan(0).WithMessage("CampusId must be greater than 0.");
    }
}
