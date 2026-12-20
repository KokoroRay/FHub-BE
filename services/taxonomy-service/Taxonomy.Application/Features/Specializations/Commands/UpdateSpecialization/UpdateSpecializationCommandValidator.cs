using FluentValidation;

namespace Taxonomy.Application.Features.Specializations.Commands.UpdateSpecialization;

// Kiểm tra dữ liệu đầu vào khi cập nhật chuyên ngành
public class UpdateSpecializationCommandValidator : AbstractValidator<UpdateSpecializationCommand>
{
    public UpdateSpecializationCommandValidator()
    {
        RuleFor(x => x.SpecializationId)
            .GreaterThan(0).WithMessage("SpecializationId must be a valid positive identifier.");

        RuleFor(x => x.SpecializationName)
            .NotEmpty().WithMessage("SpecializationName is required.")
            .MaximumLength(200).WithMessage("SpecializationName must not exceed 200 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters.");
    }
}
