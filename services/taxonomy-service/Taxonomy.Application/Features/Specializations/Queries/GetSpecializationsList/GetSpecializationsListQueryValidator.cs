using FluentValidation;

namespace Taxonomy.Application.Features.Specializations.Queries.GetSpecializationsList;

// Kiểm tra tham số đầu vào khi truy vấn danh sách chuyên ngành
public class GetSpecializationsListQueryValidator : AbstractValidator<GetSpecializationsListQuery>
{
    public GetSpecializationsListQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("PageNumber must be greater than or equal to 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");

        When(x => x.MajorId.HasValue, () =>
        {
            RuleFor(x => x.MajorId!.Value)
                .GreaterThan(0).WithMessage("MajorId must be a valid positive identifier.");
        });
    }
}
