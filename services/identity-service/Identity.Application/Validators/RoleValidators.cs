using FluentValidation;
using Identity.Application.DTOs;

namespace Identity.Application.Validators;

public class CreateRoleValidator : AbstractValidator<CreateRoleRequest>
{
    public CreateRoleValidator()
    {
        RuleFor(x => x.RoleName)
            .NotEmpty().WithMessage("Role name is required.")
            .MinimumLength(3).WithMessage("Role name must be at least 3 characters.")
            .MaximumLength(100).WithMessage("Role name cannot exceed 100 characters.")
            .Matches(@"^[a-zA-Z0-9_\-]+$").WithMessage("Role name can only contain alphanumeric characters, hyphens, and underscores.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters.");
    }
}

public class UpdateRoleValidator : AbstractValidator<UpdateRoleRequest>
{
    public UpdateRoleValidator()
    {
        RuleFor(x => x.RoleName)
            .NotEmpty().WithMessage("Role name is required.")
            .MinimumLength(3).WithMessage("Role name must be at least 3 characters.")
            .MaximumLength(100).WithMessage("Role name cannot exceed 100 characters.")
            .Matches(@"^[a-zA-Z0-9_\-]+$").WithMessage("Role name can only contain alphanumeric characters, hyphens, and underscores.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters.");
    }
}
