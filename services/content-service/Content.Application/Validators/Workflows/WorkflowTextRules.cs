namespace Content.Application.Validators.Workflows;

/// <summary>
/// Pure static text-normalisation and validation rules for Workflow content.
/// No external dependencies – easy to unit-test in isolation.
/// </summary>
public static class WorkflowTextRules
{
    private const int MaxTitleLength   = 300;
    private const int MaxSummaryLength = 1000;
    private const int MaxStepTitleLength   = 300;
    private const int MaxMediaUrlLength    = 1000;

    // ─── Normalisation ──────────────────────────────────────────────────────

    /// <summary>Collapses runs of whitespace to single spaces and trims edges.</summary>
    public static string NormalizeSingleLine(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        return System.Text.RegularExpressions.Regex
            .Replace(value.Trim(), @"\s+", " ");
    }

    // ─── Title validation ────────────────────────────────────────────────────

    public static bool IsTitleValid(string? title, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(title))
        {
            error = "Workflow title is required.";
            return false;
        }

        var normalized = NormalizeSingleLine(title);
        if (normalized.Length > MaxTitleLength)
        {
            error = $"Workflow title must not exceed {MaxTitleLength} characters.";
            return false;
        }

        return true;
    }

    // ─── Summary validation ──────────────────────────────────────────────────

    public static bool IsSummaryValid(string? summary, out string error)
    {
        error = string.Empty;
        if (summary is null) return true; // optional

        if (summary.Trim().Length > MaxSummaryLength)
        {
            error = $"Workflow summary must not exceed {MaxSummaryLength} characters.";
            return false;
        }

        return true;
    }

    // ─── Status validation ───────────────────────────────────────────────────

    private static readonly HashSet<string> AllowedStatuses =
        new(StringComparer.OrdinalIgnoreCase) { "DRAFT", "PUBLISHED" };

    public static bool IsStatusValid(string? status, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(status))
        {
            error = "Workflow status is required.";
            return false;
        }

        if (!AllowedStatuses.Contains(status))
        {
            error = "Workflow status must be 'DRAFT' or 'PUBLISHED'.";
            return false;
        }

        return true;
    }

    // ─── Steps validation ────────────────────────────────────────────────────

    /// <summary>
    /// Validates the full steps collection.
    /// Rules: at least 1 step, StepNumber >= 1, unique step numbers, non-empty title/content.
    /// </summary>
    public static bool AreStepsValid(
        IReadOnlyList<(int StepNumber, string Title, string Content, string? MediaUrl)> steps,
        out string error)
    {
        error = string.Empty;

        if (steps is null || steps.Count == 0)
        {
            error = "At least one workflow step is required.";
            return false;
        }

        var seenNumbers = new HashSet<int>();
        for (var i = 0; i < steps.Count; i++)
        {
            var (num, title, content, mediaUrl) = steps[i];

            if (num < 1)
            {
                error = $"Step at position {i + 1}: StepNumber must be >= 1.";
                return false;
            }

            if (!seenNumbers.Add(num))
            {
                error = $"Duplicate StepNumber {num} found. Each step must have a unique number.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                error = $"Step {num}: title is required.";
                return false;
            }

            if (NormalizeSingleLine(title).Length > MaxStepTitleLength)
            {
                error = $"Step {num}: title must not exceed {MaxStepTitleLength} characters.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(content))
            {
                error = $"Step {num}: content is required.";
                return false;
            }

            if (!string.IsNullOrWhiteSpace(mediaUrl) && mediaUrl.Trim().Length > MaxMediaUrlLength)
            {
                error = $"Step {num}: mediaUrl must not exceed {MaxMediaUrlLength} characters.";
                return false;
            }
        }

        return true;
    }
}
