using FluentValidation;
using Governance.Application.Features.Queries.SupportTickets;

namespace Governance.Application.Validators.SupportTickets;

public class GetSupportTicketDetailQueryValidator : AbstractValidator<GetSupportTicketDetailQuery>
{
    public GetSupportTicketDetailQueryValidator()
    {
        RuleFor(x => x.SupportTicketId)
            .GreaterThan(0).WithMessage("SupportTicketId must be greater than 0.");
    }
}
