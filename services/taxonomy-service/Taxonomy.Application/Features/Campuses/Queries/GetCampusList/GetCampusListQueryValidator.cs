using FluentValidation;

namespace Taxonomy.Application.Features.Campuses.Queries.GetCampusList;

public class GetCampusListQueryValidator : AbstractValidator<GetCampusListQuery>
{
    public GetCampusListQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("PageNumber must be at least 1.");

        RuleFor(x => x.PageSize)
            .GreaterThanOrEqualTo(1).WithMessage("PageSize must be at least 1.")
            .LessThanOrEqualTo(100).WithMessage("PageSize must not exceed 100.");

        RuleFor(x => x.SearchTerm)
            .MaximumLength(100).WithMessage("SearchTerm must not exceed 100 characters.")
            .Must(NotContainHtmlTags).WithMessage("SearchTerm must not contain HTML/XML tags or script injection.")
            .When(x => !string.IsNullOrEmpty(x.SearchTerm));
    }

    private static bool NotContainHtmlTags(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !System.Text.RegularExpressions.Regex.IsMatch(text, @"<[^>]+>");
    }
}

