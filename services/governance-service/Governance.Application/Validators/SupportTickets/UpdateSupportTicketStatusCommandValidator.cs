using System.Linq;
using System.Text.RegularExpressions;
using FluentValidation;
using Governance.Application.Features.Commands.SupportTickets;

namespace Governance.Application.Validators.SupportTickets;

// Validator kiểm tra trạng thái và người phụ trách khi nhân sự cập nhật trạng thái phiếu hỗ trợ.
public class UpdateSupportTicketStatusCommandValidator : AbstractValidator<UpdateSupportTicketStatusCommand>
{
    private static readonly string[] ValidStatuses = { "OPEN", "IN_PROGRESS", "RESOLVED", "CLOSED", "ON_HOLD", "WAITING" };
    private static readonly Regex HtmlTagRegex = new(@"<[^>]+>", RegexOptions.Compiled);

    public UpdateSupportTicketStatusCommandValidator()
    {
        RuleFor(x => x.SupportTicketId)
            .GreaterThan(0).WithMessage("SupportTicketId must be greater than 0.");

        RuleFor(x => x.Status)
            .NotEmpty().WithMessage("Status is required.")
            .MaximumLength(30).WithMessage("Status must not exceed 30 characters.")
            .Must(NotContainHtmlTags).WithMessage("Status must not contain HTML/XML tags.")
            .Must(NotContainForbiddenSpecialCharacters).WithMessage("Status contains invalid special characters.")
            .Must(status => status != null && ValidStatuses.Contains(status.Trim().ToUpper()))
            .WithMessage($"Status must be one of the following: {string.Join(", ", ValidStatuses)}.");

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
