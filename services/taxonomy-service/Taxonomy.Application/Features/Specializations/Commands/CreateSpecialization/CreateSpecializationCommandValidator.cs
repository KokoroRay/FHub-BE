using FluentValidation;

namespace Taxonomy.Application.Features.Specializations.Commands.CreateSpecialization;

// Kiểm tra dữ liệu đầu vào khi tạo mới chuyên ngành
public class CreateSpecializationCommandValidator : AbstractValidator<CreateSpecializationCommand>
{
    public CreateSpecializationCommandValidator()
    {
        RuleFor(x => x.MajorId)
            .GreaterThan(0).WithMessage("MajorId must be a valid positive identifier.");

        RuleFor(x => x.SpecializationCode)
            .NotEmpty().WithMessage("SpecializationCode is required.")
            .MaximumLength(30).WithMessage("SpecializationCode must not exceed 30 characters.")
            .Matches(@"^[A-Za-z0-9_-]+$").WithMessage("SpecializationCode can only contain alphanumeric characters, hyphens, and underscores.");

        RuleFor(x => x.SpecializationName)
            .NotEmpty().WithMessage("SpecializationName is required.")
            .MaximumLength(200).WithMessage("SpecializationName must not exceed 200 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters.");
    }
}
