using FluentValidation;
using Governance.Application.Features.Commands.SupportTickets;
using Governance.Domain.Constants;

namespace Governance.Application.Validators.SupportTickets;

// Validator kiểm tra tiêu đề, danh mục, mô tả và mức ưu tiên khi người dùng tạo phiếu hỗ trợ mới.
public class CreateSupportTicketCommandValidator : AbstractValidator<CreateSupportTicketCommand>
{
    public CreateSupportTicketCommandValidator()
    {
        RuleFor(x => x.SubmitterUserId)
            .GreaterThan(0).WithMessage("SubmitterUserId must be greater than 0.");

        RuleFor(x => x.Subject)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Subject is required.")
            .Must(s => !string.IsNullOrWhiteSpace(s)).WithMessage("Subject must not consist of only whitespace.")
            .MinimumLength(SupportTicketConstants.Limits.SubjectMinLength)
                .WithMessage($"Subject must be at least {SupportTicketConstants.Limits.SubjectMinLength} characters.")
            .MaximumLength(SupportTicketConstants.Limits.SubjectMaxLength)
                .WithMessage($"Subject cannot exceed {SupportTicketConstants.Limits.SubjectMaxLength} characters.")
            .Must(s => SupportTicketTextRules.NotContainControlCharacters(s, allowNewLines: false))
                .WithMessage("Subject must not contain control characters or newlines.")
            .Must(SupportTicketTextRules.ContainsOnlyAllowedPlainTextCharacters)
                .WithMessage($"Subject may only contain {SupportTicketTextRules.AllowedPlainTextCharactersDescription}.")
            .Must(SupportTicketTextRules.NotContainHtmlOrScript)
                .WithMessage("Subject must not contain HTML/XML tags or script injection.")
            .Must(SupportTicketTextRules.HasMeaningfulContent)
                .WithMessage("Subject must contain at least one letter or digit.")
            .Must(SupportTicketTextRules.NotContainDangerousSqlKeywords)
                .WithMessage("Subject contains prohibited keywords.");

        RuleFor(x => x.Category)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Category is required.")
            .Must(c => !string.IsNullOrWhiteSpace(c)).WithMessage("Category must not consist of only whitespace.")
            .MaximumLength(SupportTicketConstants.Limits.CategoryMaxLength)
                .WithMessage($"Category cannot exceed {SupportTicketConstants.Limits.CategoryMaxLength} characters.")
            .Must(c => SupportTicketConstants.Categories.All.Contains(SupportTicketTextRules.NormalizeCode(c)))
                .WithMessage($"Category must be one of: {string.Join(", ", SupportTicketConstants.Categories.All)}.");

        RuleFor(x => x.Description)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Description is required.")
            .Must(d => !string.IsNullOrWhiteSpace(d)).WithMessage("Description must not consist of only whitespace.")
            .MinimumLength(SupportTicketConstants.Limits.DescriptionMinLength)
                .WithMessage($"Description must be at least {SupportTicketConstants.Limits.DescriptionMinLength} characters.")
            .MaximumLength(SupportTicketConstants.Limits.DescriptionMaxLength)
                .WithMessage($"Description cannot exceed {SupportTicketConstants.Limits.DescriptionMaxLength} characters.")
            .Must(d => SupportTicketTextRules.NotContainControlCharacters(d, allowNewLines: true))
                .WithMessage("Description must not contain invalid control characters.")
            .Must(d => SupportTicketTextRules.NotContainInvisibleOrInvalidCharacters(d))
                .WithMessage("Description must not contain invisible or invalid Unicode characters.")
            .Must(SupportTicketTextRules.NotContainHtmlOrScript)
                .WithMessage("Description must not contain HTML/XML tags or script injection.")
            .Must(SupportTicketTextRules.HasMeaningfulContent)
                .WithMessage("Description must contain at least one letter or digit.")
            .Must(SupportTicketTextRules.NotContainDangerousSqlKeywords)
                .WithMessage("Description contains prohibited SQL keywords.");

        RuleFor(x => x.Priority)
            .Cascade(CascadeMode.Stop)
            .MaximumLength(SupportTicketConstants.Limits.PriorityMaxLength)
                .WithMessage($"Priority cannot exceed {SupportTicketConstants.Limits.PriorityMaxLength} characters.")
            .Must(p => SupportTicketConstants.Priorities.StudentAllowed.Contains(SupportTicketTextRules.NormalizeCode(p)))
                .WithMessage($"Priority must be one of: {string.Join(", ", SupportTicketConstants.Priorities.StudentAllowed)}. URGENT is reserved for staff.")
            .When(x => !string.IsNullOrWhiteSpace(x.Priority));
    }
}

