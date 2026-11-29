using FluentValidation;

namespace Taxonomy.Application.Features.Majors.Commands.CreateMajor;

// Validator kiểm tra dữ liệu đầu vào cho CreateMajorCommand
public class CreateMajorCommandValidator : AbstractValidator<CreateMajorCommand>
{
    public CreateMajorCommandValidator()
    {
        RuleFor(x => x.MajorCode)
            .NotEmpty().WithMessage("MajorCode is required.")
            .MaximumLength(30).WithMessage("MajorCode must not exceed 30 characters.")
            .Matches(@"^[A-Za-z0-9_-]+$").WithMessage("MajorCode can only contain alphanumeric characters, hyphens, and underscores.");

        RuleFor(x => x.MajorName)
            .NotEmpty().WithMessage("MajorName is required.")
            .MaximumLength(200).WithMessage("MajorName must not exceed 200 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters.");
    }
}
