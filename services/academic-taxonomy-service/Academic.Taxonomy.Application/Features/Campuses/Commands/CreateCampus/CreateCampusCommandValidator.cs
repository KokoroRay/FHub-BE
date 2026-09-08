using FluentValidation;

namespace Academic.Taxonomy.Application.Features.Campuses.Commands.CreateCampus;

public class CreateCampusCommandValidator : AbstractValidator<CreateCampusCommand>
{
    public CreateCampusCommandValidator()
    {
        RuleFor(x => x.CampusName)
            .NotEmpty().WithMessage("Campus name is required.")
            .MaximumLength(255).WithMessage("Campus name must not exceed 255 characters.");
    }
}
