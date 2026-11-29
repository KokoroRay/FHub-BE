using FluentValidation;
using Governance.Application.Features.Queries.SupportTickets;

namespace Governance.Application.Validators.SupportTickets;

// Validator kiểm tra ID phiếu và ID người gửi khi xem chi tiết phiếu hỗ trợ cá nhân.
public class GetOwnSupportTicketDetailQueryValidator : AbstractValidator<GetOwnSupportTicketDetailQuery>
{
    public GetOwnSupportTicketDetailQueryValidator()
    {
        RuleFor(x => x.SupportTicketId)
            .GreaterThan(0).WithMessage("SupportTicketId must be greater than 0.");

        RuleFor(x => x.SubmitterUserId)
            .GreaterThan(0).WithMessage("SubmitterUserId must be greater than 0.");
    }
}

