using FluentValidation;
using Governance.Application.Features.Commands.SupportTickets;
using System.Linq;

namespace Governance.Application.Validators.SupportTickets;

public class UpdateSupportTicketStatusCommandValidator : AbstractValidator<UpdateSupportTicketStatusCommand>
{
    private static readonly string[] ValidStatuses = { "OPEN", "IN_PROGRESS", "RESOLVED", "CLOSED", "ON_HOLD" };

    public UpdateSupportTicketStatusCommandValidator()
    {
        RuleFor(x => x.SupportTicketId)
            .GreaterThan(0).WithMessage("SupportTicketId must be greater than 0.");

        RuleFor(x => x.Status)
            .NotEmpty().WithMessage("Status is required.")
            .Must(status => status != null && ValidStatuses.Contains(status.ToUpper()))
            .WithMessage($"Status must be one of the following: {string.Join(", ", ValidStatuses)}.");

        RuleFor(x => x.HandlerAccountId)
            .GreaterThan(0).WithMessage("HandlerAccountId must be greater than 0.")
            .When(x => x.HandlerAccountId.HasValue);
    }
}
