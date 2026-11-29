using System.Linq;
using System.Text.RegularExpressions;
using FluentValidation;
using Governance.Application.Features.Queries.SupportTickets;

namespace Governance.Application.Validators.SupportTickets;

// Validator kiểm tra tham số lọc, tìm kiếm và phân trang cho danh sách phiếu hỗ trợ quản trị.
public class GetSupportTicketsListQueryValidator : AbstractValidator<GetSupportTicketsListQuery>
{
    private static readonly string[] ValidStatuses = { "OPEN", "IN_PROGRESS", "RESOLVED", "CLOSED", "ON_HOLD", "WAITING" };
    private static readonly string[] ValidPriorities = { "LOW", "NORMAL", "MEDIUM", "HIGH", "URGENT" };
    private static readonly Regex HtmlTagRegex = new(@"<[^>]+>", RegexOptions.Compiled);

    public GetSupportTicketsListQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("PageNumber must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");

        RuleFor(x => x.Status)
            .MaximumLength(30).WithMessage("Status must not exceed 30 characters.")
            .Must(NotContainHtmlTags).WithMessage("Status must not contain HTML/XML tags.")
            .Must(status => ValidStatuses.Contains(status!.Trim().ToUpper()))
            .WithMessage($"Status must be one of the following: {string.Join(", ", ValidStatuses)}.")
            .When(x => !string.IsNullOrWhiteSpace(x.Status));

        RuleFor(x => x.Priority)
            .MaximumLength(20).WithMessage("Priority must not exceed 20 characters.")
            .Must(NotContainHtmlTags).WithMessage("Priority must not contain HTML/XML tags.")
            .Must(priority => ValidPriorities.Contains(priority!.Trim().ToUpper()))
            .WithMessage($"Priority must be one of the following: {string.Join(", ", ValidPriorities)}.")
            .When(x => !string.IsNullOrWhiteSpace(x.Priority));

        RuleFor(x => x.Category)
            .MaximumLength(50).WithMessage("Category must not exceed 50 characters.")
            .Must(NotContainHtmlTags).WithMessage("Category must not contain HTML/XML tags.")
            .Must(NotContainForbiddenSpecialCharacters).WithMessage("Category contains invalid special characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Category));

        RuleFor(x => x.SearchTerm)
            .MaximumLength(100).WithMessage("SearchTerm must not exceed 100 characters.")
            .Must(NotContainHtmlTags).WithMessage("SearchTerm must not contain HTML/XML tags.")
            .When(x => !string.IsNullOrWhiteSpace(x.SearchTerm));

        RuleFor(x => x.SubmitterAccountId)
            .GreaterThan(0).WithMessage("SubmitterAccountId must be greater than 0.")
            .When(x => x.SubmitterAccountId.HasValue);

        RuleFor(x => x.HandlerAccountId)
            .GreaterThan(0).WithMessage("HandlerAccountId must be greater than 0.")
            .When(x => x.HandlerAccountId.HasValue);
    }

    private static bool NotContainHtmlTags(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !HtmlTagRegex.IsMatch(text);
    }

    private static bool NotContainForbiddenSpecialCharacters(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        const string forbidden = "@#$%^*!~<>?/|{}[]`\\";
        return !text.Any(c => forbidden.Contains(c));
    }
}
