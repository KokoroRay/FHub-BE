using FluentValidation;

namespace Academic.Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;

public class UpdateCampusCommandValidator : AbstractValidator<UpdateCampusCommand>
{
    public UpdateCampusCommandValidator()
    {
        RuleFor(x => x.CampusId)
            .GreaterThan(0).WithMessage("Campus ID must be a positive integer.");

        RuleFor(x => x.CampusName)
            .NotEmpty().WithMessage("Campus name is required.")
            .MaximumLength(255).WithMessage("Campus name must not exceed 255 characters.");
    }
}
