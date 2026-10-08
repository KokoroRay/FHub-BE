using FluentValidation;

namespace Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;

public class UpdateCampusCommandValidator : AbstractValidator<UpdateCampusCommand>
{
    public UpdateCampusCommandValidator()
    {
        RuleFor(x => x.CampusId)
            .GreaterThan(0).WithMessage("CampusId must be greater than 0.");

        RuleFor(x => x.CampusCode)
            .NotEmpty().WithMessage("CampusCode is required.")
            .MaximumLength(20).WithMessage("CampusCode must not exceed 20 characters.")
            .Matches(@"^[A-Za-z0-9_-]+$").WithMessage("CampusCode can only contain alphanumeric characters, hyphens, and underscores.");

        RuleFor(x => x.CampusName)
            .NotEmpty().WithMessage("CampusName is required.")
            .MaximumLength(150).WithMessage("CampusName must not exceed 150 characters.")
            .Must(NotContainForbiddenSpecialCharacters).WithMessage("CampusName contains invalid special characters.")
            .Matches(@"^(?!\s)(?!.*\s{2,})(?!.*\s$).*$").WithMessage("CampusName must not contain leading/trailing spaces or multiple consecutive spaces.");

        RuleFor(x => x.City)
            .NotEmpty().WithMessage("City is required.")
            .MaximumLength(100).WithMessage("City must not exceed 100 characters.")
            .Must(NotContainForbiddenSpecialCharacters).WithMessage("City contains invalid special characters.")
            .Matches(@"^(?!\s)(?!.*\s{2,})(?!.*\s$).*$").WithMessage("City must not contain leading/trailing spaces or multiple consecutive spaces.");

        RuleFor(x => x.Address)
            .MaximumLength(500).WithMessage("Address must not exceed 500 characters.")
            .Must(NotContainHtmlTags).WithMessage("Address must not contain HTML/XML tags or script injection.")
            .Matches(@"^(?!\s)(?!.*\s{2,})(?!.*\s$).*$").When(x => !string.IsNullOrEmpty(x.Address)).WithMessage("Address must not contain leading/trailing spaces or multiple consecutive spaces.");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters.")
            .Must(NotContainHtmlTags).WithMessage("Description must not contain HTML/XML tags or script injection.")
            .Matches(@"^(?!\s)(?!.*\s{2,})(?!.*\s$).*$").When(x => !string.IsNullOrEmpty(x.Description)).WithMessage("Description must not contain leading/trailing spaces or multiple consecutive spaces.");
    }

    private bool NotContainForbiddenSpecialCharacters(string text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        string forbidden = "@#$%^&*!~<>?/|{}[]`\\";
        return !text.Any(c => forbidden.Contains(c));
    }

    private bool NotContainHtmlTags(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        // Basic check to prevent <tag> or <script>
        return !System.Text.RegularExpressions.Regex.IsMatch(text, @"<[^>]+>");
    }
}
