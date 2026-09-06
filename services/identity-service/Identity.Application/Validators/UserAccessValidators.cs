using FluentValidation;
using Identity.Application.DTOs;

namespace Identity.Application.Validators;

public class AttachRoleToUserValidator : AbstractValidator<AttachRoleToUserRequest>
{
    public AttachRoleToUserValidator()
    {
        RuleFor(x => x.RoleId)
            .GreaterThan(0).WithMessage("Valid Role ID is required.");
    }
}

public class AttachInlinePolicyToUserValidator : AbstractValidator<AttachInlinePolicyToUserRequest>
{
    public AttachInlinePolicyToUserValidator()
    {
        RuleFor(x => x.PolicyId)
            .GreaterThan(0).WithMessage("Valid Policy ID is required.");
    }
}
