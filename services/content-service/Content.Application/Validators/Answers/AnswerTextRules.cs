using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Content.Application.Validators.Answers;

/// <summary>
/// Pure static text-normalisation and validation rules for Alumni Expert Answers and Q&amp;A.
/// </summary>
public static class AnswerTextRules
{
    public const int MinPlainTextLength = 10;
    public const int MaxBodyBytes = 128_000;
    public const int MinQuestionTitleLength = 5;
    public const int MaxQuestionTitleLength = 300;
    public const int MaxSemanticTagsCount = 10;

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(250);

    private static readonly Regex MultiWhitespaceRegex =
        new(@"\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex HtmlTagStripRegex =
        new(@"<[^>]+>", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex DangerousXssRegex =
        new(@"<\s*/?\s*(script|iframe|object|embed|svg|form|input|button|style|link|meta)\b|javascript\s*:|vbscript\s*:|data\s*:\s*text/html|\bon[a-z]{2,}\s*=",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex SqlInjectionKeywordsRegex =
        new(@"(\b(DROP\s+TABLE|ALTER\s+TABLE|TRUNCATE\s+TABLE|DELETE\s+FROM|INSERT\s+INTO|EXEC(\s+xp_)?|UNION\s+ALL\s+SELECT|UNION\s+SELECT)\b|'\s*OR\s*('?[0-9a-zA-Z]+'?\s*=\s*'?[0-9a-zA-Z]+'|1\s*=\s*1)|--\s*$|;\s*--|/\*[\s\S]*?\*/)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex PlainTextTitleWhitelistRegex =
        new(@"^[\p{L}\p{M}\p{N}\p{Pd} .,_:()'""?!/\\+&#%]+$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex MeaningfulCharRegex =
        new(@"[\p{L}\p{N}]", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    public static string NormalizeSingleLine(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        return MultiWhitespaceRegex.Replace(value.Trim(), " ");
    }

    public static bool NotContainControlCharacters(string? text, bool allowNewLines)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !text.Any(c => char.IsControl(c) && !(allowNewLines && (c == '\r' || c == '\n' || c == '\t')));
    }

    public static bool NotContainInvisibleOrUnpairedSurrogates(string? text, bool allowEmojis = false)
    {
        if (string.IsNullOrEmpty(text)) return true;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (char.IsHighSurrogate(c))
            {
                if (!allowEmojis) return false;
                if (i + 1 >= text.Length || !char.IsLowSurrogate(text[i + 1])) return false;
                i++;
                continue;
            }
            if (char.IsLowSurrogate(c)) return false;
            var category = char.GetUnicodeCategory(c);
            if (category is UnicodeCategory.Format or UnicodeCategory.PrivateUse)
                return false;
            if (!allowEmojis && category == UnicodeCategory.OtherSymbol)
                return false;
        }
        return true;
    }

    public static bool NotContainDangerousXss(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !DangerousXssRegex.IsMatch(text);
    }

    public static bool NotContainDangerousSqlKeywords(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !SqlInjectionKeywordsRegex.IsMatch(text);
    }

    public static string ExtractReadablePlainText(string? htmlOrText)
    {
        if (string.IsNullOrWhiteSpace(htmlOrText)) return string.Empty;
        var withoutTags = HtmlTagStripRegex.Replace(htmlOrText, " ");
        var decoded = WebUtility.HtmlDecode(withoutTags);
        return NormalizeSingleLine(decoded);
    }

    public static bool HasEnoughReadableText(string? htmlOrText, int minChars = MinPlainTextLength)
    {
        var plain = ExtractReadablePlainText(htmlOrText);
        if (plain.Length < minChars) return false;
        return MeaningfulCharRegex.IsMatch(plain);
    }

    public static bool IsAnswerBodyValid(string? body, bool isAnonymous, out string error)
    {
        error = string.Empty;

        if (isAnonymous)
        {
            error = "Alumni expert answers cannot be posted anonymously.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            error = "Answer body is required.";
            return false;
        }

        if (Encoding.UTF8.GetByteCount(body) > MaxBodyBytes)
        {
            error = $"Answer body must not exceed {MaxBodyBytes} UTF-8 bytes.";
            return false;
        }

        if (!NotContainControlCharacters(body, allowNewLines: true))
        {
            error = "Answer body contains invalid control characters.";
            return false;
        }

        if (!NotContainInvisibleOrUnpairedSurrogates(body, allowEmojis: false))
        {
            error = "Answer body must not contain emojis or invisible format characters.";
            return false;
        }

        if (!NotContainDangerousXss(body))
        {
            error = "Answer body contains disallowed script or XSS injection patterns.";
            return false;
        }

        if (!NotContainDangerousSqlKeywords(body))
        {
            error = "Answer body contains disallowed SQL injection patterns.";
            return false;
        }

        if (!HasEnoughReadableText(body, MinPlainTextLength))
        {
            error = $"Answer body must contain at least {MinPlainTextLength} characters of readable text.";
            return false;
        }

        return true;
    }

    public static bool IsQuestionTitleValid(string? title, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(title))
        {
            error = "Question title is required.";
            return false;
        }

        if (!NotContainControlCharacters(title, allowNewLines: false)
            || !NotContainInvisibleOrUnpairedSurrogates(title, allowEmojis: false))
        {
            error = "Question title contains invalid control characters or emojis.";
            return false;
        }

        if (HtmlTagStripRegex.IsMatch(title) || !NotContainDangerousXss(title) || !NotContainDangerousSqlKeywords(title))
        {
            error = "Question title must not contain HTML, script, or SQL injection patterns.";
            return false;
        }

        var normalized = NormalizeSingleLine(title);
        if (normalized.Length < MinQuestionTitleLength || normalized.Length > MaxQuestionTitleLength)
        {
            error = $"Question title must be between {MinQuestionTitleLength} and {MaxQuestionTitleLength} characters.";
            return false;
        }

        if (!MeaningfulCharRegex.IsMatch(normalized) || !PlainTextTitleWhitelistRegex.IsMatch(normalized))
        {
            error = "Question title contains disallowed special characters.";
            return false;
        }

        return true;
    }
}

