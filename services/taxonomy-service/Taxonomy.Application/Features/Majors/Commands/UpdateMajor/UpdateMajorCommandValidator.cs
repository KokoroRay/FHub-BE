using FluentValidation;

namespace Taxonomy.Application.Features.Majors.Commands.UpdateMajor;

// Validator kiểm tra dữ liệu đầu vào cho UpdateMajorCommand
public class UpdateMajorCommandValidator : AbstractValidator<UpdateMajorCommand>
{
    public UpdateMajorCommandValidator()
    {
        RuleFor(x => x.MajorId)
            .GreaterThan(0).WithMessage("MajorId must be greater than 0.");

        RuleFor(x => x.MajorName)
            .NotEmpty().WithMessage("MajorName is required.")
            .MaximumLength(200).WithMessage("MajorName must not exceed 200 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters.");
    }
}
