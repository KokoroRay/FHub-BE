using FluentValidation;

namespace Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;

public class UpdateCampusCommandValidator : AbstractValidator<UpdateCampusCommand>
{
    public UpdateCampusCommandValidator()
    {
        RuleFor(x => x.CampusId)
            .GreaterThan(0).WithMessage("CampusId must be greater than 0.");

        RuleFor(x => x.CampusCode)
            .NotEmpty().WithMessage("CampusCode is required.")
            .MaximumLength(20).WithMessage("CampusCode must not exceed 20 characters.")
            .Matches(@"^[A-Za-z0-9_-]+$").WithMessage("CampusCode can only contain alphanumeric characters, hyphens, and underscores.");

        RuleFor(x => x.CampusName)
            .NotEmpty().WithMessage("CampusName is required.")
            .MaximumLength(150).WithMessage("CampusName must not exceed 150 characters.");

        RuleFor(x => x.City)
            .NotEmpty().WithMessage("City is required.")
            .MaximumLength(100).WithMessage("City must not exceed 100 characters.");

        RuleFor(x => x.Address)
            .MaximumLength(500).WithMessage("Address must not exceed 500 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters.");
    }
}
