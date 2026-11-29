using FluentValidation;
using Governance.Application.Features.Commands.SupportTickets;
using Governance.Domain.Constants;

namespace Governance.Application.Validators.SupportTickets;

// Validator kiểm tra nội dung và URL đính kèm khi người dùng gửi phản hồi vào phiếu hỗ trợ của mình.
public class AddOwnSupportTicketReplyCommandValidator : AbstractValidator<AddOwnSupportTicketReplyCommand>
{
    public AddOwnSupportTicketReplyCommandValidator()
    {
        RuleFor(x => x.SupportTicketId)
            .GreaterThan(0).WithMessage("SupportTicketId must be greater than 0.");

        RuleFor(x => x.SubmitterUserId)
            .GreaterThan(0).WithMessage("SubmitterUserId must be greater than 0.");

        RuleFor(x => x.Body)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Body is required.")
            .Must(b => !string.IsNullOrWhiteSpace(b)).WithMessage("Body must not consist of only whitespace.")
            .MinimumLength(SupportTicketConstants.Limits.ReplyBodyMinLength)
                .WithMessage($"Body must be at least {SupportTicketConstants.Limits.ReplyBodyMinLength} characters.")
            .MaximumLength(SupportTicketConstants.Limits.ReplyBodyMaxLength)
                .WithMessage($"Body cannot exceed {SupportTicketConstants.Limits.ReplyBodyMaxLength} characters.")
            .Must(b => SupportTicketTextRules.NotContainControlCharacters(b, allowNewLines: true))
                .WithMessage("Body must not contain invalid control characters.")
            .Must(b => SupportTicketTextRules.NotContainInvisibleOrInvalidCharacters(b))
                .WithMessage("Body must not contain invisible or invalid Unicode characters.")
            .Must(SupportTicketTextRules.NotContainHtmlOrScript)
                .WithMessage("Body must not contain HTML/XML tags or script injection.")
            .Must(SupportTicketTextRules.HasMeaningfulContent)
                .WithMessage("Body must contain at least one letter or digit.")
            .Must(SupportTicketTextRules.NotContainDangerousSqlKeywords)
                .WithMessage("Body contains prohibited SQL keywords.");

        RuleFor(x => x.AttachmentUrl)
            .Cascade(CascadeMode.Stop)
            .MaximumLength(SupportTicketConstants.Limits.AttachmentUrlMaxLength)
                .WithMessage($"AttachmentUrl cannot exceed {SupportTicketConstants.Limits.AttachmentUrlMaxLength} characters.")
            .Must(SupportTicketTextRules.NotContainHtmlOrScript)
                .WithMessage("AttachmentUrl must not contain HTML/XML tags or script injection.")
            .Must(SupportTicketTextRules.BeValidHttpUrl)
                .WithMessage("AttachmentUrl must be a valid HTTP or HTTPS URL.")
            .When(x => !string.IsNullOrWhiteSpace(x.AttachmentUrl));
    }
}

