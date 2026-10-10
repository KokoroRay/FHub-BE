using FluentValidation;
using Governance.Application.Features.Commands.SupportTickets;

namespace Governance.Application.Validators.SupportTickets;

public class AddSupportTicketReplyCommandValidator : AbstractValidator<AddSupportTicketReplyCommand>
{
    public AddSupportTicketReplyCommandValidator()
    {
        RuleFor(x => x.SupportTicketId)
            .GreaterThan(0).WithMessage("SupportTicketId must be greater than 0.");

        RuleFor(x => x.SenderAccountId)
            .GreaterThan(0).WithMessage("SenderAccountId must be greater than 0.");

        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Body is required.")
            .MaximumLength(4000).WithMessage("Body cannot exceed 4000 characters.");

        RuleFor(x => x.AttachmentUrl)
            .MaximumLength(1000).WithMessage("AttachmentUrl cannot exceed 1000 characters.")
            .When(x => !string.IsNullOrEmpty(x.AttachmentUrl));
    }
}
