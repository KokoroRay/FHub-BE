using FluentValidation;
using Governance.Application.Features.Queries.SupportTickets;

namespace Governance.Application.Validators.SupportTickets;

// Validator kiểm tra mã phiếu hỗ trợ hợp lệ khi nhân sự xem chi tiết phiếu.
public class GetSupportTicketDetailQueryValidator : AbstractValidator<GetSupportTicketDetailQuery>
{
    public GetSupportTicketDetailQueryValidator()
    {
        RuleFor(x => x.SupportTicketId)
            .GreaterThan(0).WithMessage("SupportTicketId must be greater than 0.");
    }
}
