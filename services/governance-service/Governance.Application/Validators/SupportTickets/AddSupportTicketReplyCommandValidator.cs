using System;
using System.Text.RegularExpressions;
using FluentValidation;
using Governance.Application.Features.Commands.SupportTickets;

namespace Governance.Application.Validators.SupportTickets;

// Validator kiểm tra nội dung phản hồi và tệp đính kèm khi nhân sự trả lời phiếu hỗ trợ.
public class AddSupportTicketReplyCommandValidator : AbstractValidator<AddSupportTicketReplyCommand>
{
    private static readonly Regex HtmlTagRegex = new(@"<[^>]+>", RegexOptions.Compiled);

    public AddSupportTicketReplyCommandValidator()
    {
        RuleFor(x => x.SupportTicketId)
            .GreaterThan(0).WithMessage("SupportTicketId must be greater than 0.");

        RuleFor(x => x.SenderAccountId)
            .GreaterThan(0).WithMessage("SenderAccountId must be greater than 0.");

        RuleFor(x => x.Body)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Body is required.")
            .Must(b => !string.IsNullOrWhiteSpace(b)).WithMessage("Body must not consist of only whitespace.")
            .MinimumLength(2).WithMessage("Body must be at least 2 characters.")
            .MaximumLength(4000).WithMessage("Body cannot exceed 4000 characters.")
            .Must(NotContainHtmlTags).WithMessage("Body must not contain HTML/XML tags or script injection.");

        RuleFor(x => x.AttachmentUrl)
            .MaximumLength(1000).WithMessage("AttachmentUrl cannot exceed 1000 characters.")
            .Must(NotContainHtmlTags).WithMessage("AttachmentUrl must not contain HTML/XML tags.")
            .Must(BeValidHttpUrl).WithMessage("AttachmentUrl must be a valid HTTP or HTTPS URL.")
            .When(x => !string.IsNullOrWhiteSpace(x.AttachmentUrl));
    }

    private static bool NotContainHtmlTags(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !HtmlTagRegex.IsMatch(text);
    }

    private static bool BeValidHttpUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return true;
        return Uri.TryCreate(url, UriKind.Absolute, out var uriResult)
            && (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps);
    }
}
