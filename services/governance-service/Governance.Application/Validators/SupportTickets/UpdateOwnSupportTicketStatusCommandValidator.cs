using FluentValidation;
using Governance.Application.Features.Commands.SupportTickets;
using Governance.Domain.Constants;

namespace Governance.Application.Validators.SupportTickets;

public class UpdateOwnSupportTicketStatusCommandValidator : AbstractValidator<UpdateOwnSupportTicketStatusCommand>
{
    public UpdateOwnSupportTicketStatusCommandValidator()
    {
        RuleFor(x => x.SupportTicketId)
            .GreaterThan(0).WithMessage("SupportTicketId must be greater than 0.");

        RuleFor(x => x.SubmitterUserId)
            .GreaterThan(0).WithMessage("SubmitterUserId must be greater than 0.");

        RuleFor(x => x.Status)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Status is required.")
            .Must(s => !string.IsNullOrWhiteSpace(s)).WithMessage("Status must not consist of only whitespace.")
            .MaximumLength(SupportTicketConstants.Limits.StatusMaxLength)
                .WithMessage($"Status cannot exceed {SupportTicketConstants.Limits.StatusMaxLength} characters.")
            .Must(s => SupportTicketConstants.Statuses.StudentRequestable.Contains(SupportTicketTextRules.NormalizeCode(s)))
                .WithMessage($"Students are only permitted to transition ticket status to {string.Join(" or ", SupportTicketConstants.Statuses.StudentRequestable)}.");
    }
}

