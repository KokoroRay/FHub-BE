using FluentValidation;

namespace Taxonomy.Application.Features.Campuses.Queries.GetCampusById;

// Validator kiểm tra CampusId hợp lệ cho GetCampusByIdQuery
public class GetCampusByIdQueryValidator : AbstractValidator<GetCampusByIdQuery>
{
    public GetCampusByIdQueryValidator()
    {
        RuleFor(x => x.CampusId)
            .GreaterThan(0).WithMessage("CampusId must be greater than 0.");
    }
}
