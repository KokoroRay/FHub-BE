using FluentValidation;
using Taxonomy.Application.Features.Commands.CourseNodes;

namespace Taxonomy.Application.Validators.CourseNodes;

/// <summary>
/// FluentValidation rules for <see cref="UpdateCourseNodeCommand"/>.
/// CourseCode is excluded — it is immutable once created.
/// </summary>
public sealed class UpdateCourseNodeValidator : AbstractValidator<UpdateCourseNodeCommand>
{
    public UpdateCourseNodeValidator()
    {
        RuleFor(x => x.CourseNodeId)
            .GreaterThan(0).WithMessage("A valid CourseNodeId must be provided.");

        RuleFor(x => x.CourseName)
            .NotEmpty().WithMessage("CourseName is required.")
            .MaximumLength(300).WithMessage("CourseName must not exceed 300 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(2000).WithMessage("Description must not exceed 2000 characters.")
            .When(x => x.Description is not null);

        RuleFor(x => x.CreditCount)
            .InclusiveBetween((short)1, (short)20)
                .WithMessage("CreditCount must be between 1 and 20.")
            .When(x => x.CreditCount.HasValue);
    }
}
