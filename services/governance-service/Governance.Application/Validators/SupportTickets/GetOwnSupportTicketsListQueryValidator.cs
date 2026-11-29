using FluentValidation;
using Governance.Application.Features.Queries.SupportTickets;
using Governance.Domain.Constants;

namespace Governance.Application.Validators.SupportTickets;

// Validator kiểm tra tham số lọc, tìm kiếm và phân trang cho danh sách phiếu hỗ trợ cá nhân.
public class GetOwnSupportTicketsListQueryValidator : AbstractValidator<GetOwnSupportTicketsListQuery>
{
    public GetOwnSupportTicketsListQueryValidator()
    {
        RuleFor(x => x.SubmitterUserId)
            .GreaterThan(0).WithMessage("SubmitterUserId must be greater than 0.");

        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("PageNumber must be greater than or equal to 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, SupportTicketConstants.Limits.MaxPageSize)
                .WithMessage($"PageSize must be between 1 and {SupportTicketConstants.Limits.MaxPageSize}.");

        RuleFor(x => x.Status)
            .Must(s => SupportTicketConstants.Statuses.All.Contains(SupportTicketTextRules.NormalizeCode(s)))
                .WithMessage($"Status must be one of: {string.Join(", ", SupportTicketConstants.Statuses.All)}.")
            .When(x => !string.IsNullOrWhiteSpace(x.Status));

        RuleFor(x => x.Priority)
            .Must(p => SupportTicketConstants.Priorities.All.Contains(SupportTicketTextRules.NormalizeCode(p)))
                .WithMessage($"Priority must be one of: {string.Join(", ", SupportTicketConstants.Priorities.All)}.")
            .When(x => !string.IsNullOrWhiteSpace(x.Priority));

        RuleFor(x => x.Category)
            .Must(c => SupportTicketConstants.Categories.All.Contains(SupportTicketTextRules.NormalizeCode(c)))
                .WithMessage($"Category must be one of: {string.Join(", ", SupportTicketConstants.Categories.All)}.")
            .When(x => !string.IsNullOrWhiteSpace(x.Category));

        RuleFor(x => x.SearchTerm)
            .MaximumLength(SupportTicketConstants.Limits.SearchTermMaxLength)
                .WithMessage($"SearchTerm cannot exceed {SupportTicketConstants.Limits.SearchTermMaxLength} characters.")
            .Must(SupportTicketTextRules.NotContainHtmlOrScript)
                .WithMessage("SearchTerm must not contain HTML/XML tags or script injection.")
            .When(x => !string.IsNullOrWhiteSpace(x.SearchTerm));
    }
}

