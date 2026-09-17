using FluentValidation;

namespace Academic.Taxonomy.Application.Features.Campuses.Commands.CreateCampus;

/// <summary>
/// Validates CreateCampusCommand input before reaching the handler.
/// Rules aligned with Academic_Campus DB schema constraints.
/// </summary>
public class CreateCampusCommandValidator : AbstractValidator<CreateCampusCommand>
{
    public CreateCampusCommandValidator()
    {
        // CampusCode: Bắt buộc, tối đa 20 ký tự (theo DB: VARCHAR(20) NOT NULL UNIQUE)
        RuleFor(x => x.CampusCode)
            .NotEmpty().WithMessage("Campus code is required.")
            .MaximumLength(20).WithMessage("Campus code must not exceed 20 characters.");

        // CampusName: Bắt buộc, tối đa 150 ký tự (theo DB: VARCHAR(150) NOT NULL)
        RuleFor(x => x.CampusName)
            .NotEmpty().WithMessage("Campus name is required.")
            .MaximumLength(150).WithMessage("Campus name must not exceed 150 characters.");

        // Address: Không bắt buộc nhưng tối đa 300 ký tự nếu có (theo DB: VARCHAR(300) NULL)
        RuleFor(x => x.Address)
            .MaximumLength(300).WithMessage("Address must not exceed 300 characters.")
            .When(x => x.Address != null);
    }
}
