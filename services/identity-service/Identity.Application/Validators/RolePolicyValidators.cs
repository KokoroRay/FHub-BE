using FluentValidation;
using Identity.Application.DTOs;

namespace Identity.Application.Validators;

public class AttachPolicyToRoleValidator : AbstractValidator<AttachPolicyToRoleRequest>
{
    public AttachPolicyToRoleValidator()
    {
        RuleFor(x => x.PolicyId)
            .GreaterThan(0).WithMessage("Valid Policy ID is required.");
    }
}
