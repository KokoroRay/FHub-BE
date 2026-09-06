using FluentValidation;
using Identity.Application.DTOs;

namespace Identity.Application.Validators;

public class CreatePolicyValidator : AbstractValidator<CreatePolicyRequest>
{
    public CreatePolicyValidator()
    {
        RuleFor(x => x.PolicyName)
            .NotEmpty().WithMessage("Policy name is required.")
            .MinimumLength(3).WithMessage("Policy name must be at least 3 characters.")
            .MaximumLength(150).WithMessage("Policy name cannot exceed 150 characters.")
            .Matches(@"^[a-zA-Z0-9_\-:]+$").WithMessage("Policy name can only contain alphanumeric characters, hyphens, colons, and underscores.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters.");
    }
}
