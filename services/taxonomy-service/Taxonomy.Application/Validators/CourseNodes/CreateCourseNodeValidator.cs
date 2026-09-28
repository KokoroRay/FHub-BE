using FluentValidation;
using Taxonomy.Application.Features.Commands.CourseNodes;

namespace Taxonomy.Application.Validators.CourseNodes;

/// <summary>
/// FluentValidation rules for <see cref="CreateCourseNodeCommand"/>.
/// Runs via MediatR ValidationBehavior pipeline before the handler.
/// </summary>
public sealed class CreateCourseNodeValidator : AbstractValidator<CreateCourseNodeCommand>
{
    public CreateCourseNodeValidator()
    {
        RuleFor(x => x.CourseCode)
            .NotEmpty().WithMessage("CourseCode is required.")
            .MaximumLength(30).WithMessage("CourseCode must not exceed 30 characters.")
            .Matches(@"^[A-Za-z0-9\-_]+$")
                .WithMessage("CourseCode may only contain letters, digits, hyphens, and underscores.");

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
