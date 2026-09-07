using FluentValidation;

namespace Academic.Taxonomy.Application.Features.Majors.Commands.CreateMajor;

public class CreateMajorCommandValidator : AbstractValidator<CreateMajorCommand>
{
    public CreateMajorCommandValidator()
    {
        RuleFor(v => v.Dto.MajorName)
            .NotEmpty().WithMessage("Major Name is required.")
            .MaximumLength(255).WithMessage("Major Name must not exceed 255 characters.");

        RuleFor(v => v.Dto.CampusId)
            .GreaterThan(0).WithMessage("CampusId must be greater than 0.");
    }
}
