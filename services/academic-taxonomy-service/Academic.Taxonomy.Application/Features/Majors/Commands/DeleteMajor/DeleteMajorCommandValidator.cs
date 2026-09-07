using FluentValidation;

namespace Academic.Taxonomy.Application.Features.Majors.Commands.DeleteMajor;

public class DeleteMajorCommandValidator : AbstractValidator<DeleteMajorCommand>
{
    public DeleteMajorCommandValidator()
    {
        RuleFor(v => v.MajorId)
            .GreaterThan(0).WithMessage("MajorId must be greater than 0.");
    }
}
