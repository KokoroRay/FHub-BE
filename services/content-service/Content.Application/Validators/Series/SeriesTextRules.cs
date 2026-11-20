namespace Content.Application.Validators.Series;

/// <summary>
/// Pure, stateless validation and normalisation rules for Series text fields.
/// </summary>
public static class SeriesTextRules
{
    private static readonly HashSet<string> ValidStatuses =
        new(StringComparer.OrdinalIgnoreCase) { "DRAFT", "PUBLISHED" };

    private static readonly HashSet<string> ValidContentTypes =
        new(StringComparer.OrdinalIgnoreCase) { "ARTICLE", "WORKFLOW", "QUESTION" };

    /// <summary>Collapses multiple internal whitespace runs into single spaces and trims.</summary>
    public static string NormalizeSingleLine(string input) =>
        System.Text.RegularExpressions.Regex.Replace(input.Trim(), @"\s+", " ");

    /// <summary>Validates and normalises a series title.</summary>
    public static bool IsTitleValid(string raw, out string error)
    {
        var title = NormalizeSingleLine(raw);
        if (string.IsNullOrWhiteSpace(title))
        {
            error = "Series title cannot be blank.";
            return false;
        }
        if (title.Length > 300)
        {
            error = "Series title must not exceed 300 characters.";
            return false;
        }
        error = string.Empty;
        return true;
    }

    /// <summary>Validates a series status string.</summary>
    public static bool IsStatusValid(string raw, out string error)
    {
        if (ValidStatuses.Contains(raw))
        {
            error = string.Empty;
            return true;
        }
        error = "Series status must be DRAFT or PUBLISHED.";
        return false;
    }

    /// <summary>Validates a content type for series items.</summary>
    public static bool IsContentTypeValid(string raw, out string error)
    {
        if (ValidContentTypes.Contains(raw.Trim().ToUpperInvariant()))
        {
            error = string.Empty;
            return true;
        }
        error = "Content type must be ARTICLE, WORKFLOW, or QUESTION.";
        return false;
    }
}
