using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Content.Application.Validators.Articles;

/// <summary>
/// Pure static text-normalisation and validation rules for Alumni Career and Industry Articles.
/// </summary>
public static class AlumniArticleTextRules
{
    public const int MinTitleLength = 5;
    public const int MaxTitleLength = 300;
    public const int MaxSummaryLength = 1000;
    public const int MaxCoverImageUrlLength = 1000;
    public const int MaxContentBytes = 256_000;
    public const int MaxSemanticTagsCount = 10;

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(250);

    private static readonly Regex MultiWhitespaceRegex =
        new(@"\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex HtmlTagRegex =
        new(@"<\s*/?\s*[a-zA-Z!?][^>]*>", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex ScriptInjectionRegex =
        new(@"(javascript\s*:|vbscript\s*:|data\s*:\s*text/html|on[a-z]{2,}\s*=)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex SqlInjectionKeywordsRegex =
        new(@"(\b(DROP\s+TABLE|ALTER\s+TABLE|TRUNCATE\s+TABLE|DELETE\s+FROM|INSERT\s+INTO|EXEC(\s+xp_)?|UNION\s+ALL\s+SELECT|UNION\s+SELECT)\b|'\s*OR\s*('?[0-9a-zA-Z]+'?\s*=\s*'?[0-9a-zA-Z]+'|1\s*=\s*1)|--\s*$|;\s*--|/\*[\s\S]*?\*/)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);

    // Allows Unicode letters, marks, digits, dashes (hyphen/en-dash/em-dash), spaces, and safe technical punctuation.
    // Explicitly rejects @ $ ^ * ~ < > | { } [ ] ` and emojis/symbols.
    private static readonly Regex PlainTextTitleWhitelistRegex =
        new(@"^[\p{L}\p{M}\p{N}\p{Pd} .,_:()'""?!/\\+&#%]+$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex MeaningfulCharRegex =
        new(@"[\p{L}\p{N}]", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    public static readonly HashSet<string> AllowedStatuses =
        new(StringComparer.OrdinalIgnoreCase) { "DRAFT", "PUBLISHED" };

    public static readonly HashSet<string> AllowedArticleTypes =
        new(StringComparer.OrdinalIgnoreCase) { "ARTICLE", "CAREER_ARTICLE", "INDUSTRY_ARTICLE" };

    public static string NormalizeSingleLine(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        return MultiWhitespaceRegex.Replace(value.Trim(), " ");
    }

    public static bool NotContainHtmlOrScript(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !HtmlTagRegex.IsMatch(text) && !ScriptInjectionRegex.IsMatch(text);
    }

    public static bool NotContainDangerousSqlKeywords(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !SqlInjectionKeywordsRegex.IsMatch(text);
    }

    public static bool NotContainControlCharacters(string? text, bool allowNewLines)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !text.Any(c => char.IsControl(c) && !(allowNewLines && (c == '\r' || c == '\n' || c == '\t')));
    }

    public static bool NotContainInvisibleOrEmojiCharacters(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (char.IsSurrogate(c))
                return false;
            var category = char.GetUnicodeCategory(c);
            if (category is UnicodeCategory.Format or UnicodeCategory.OtherSymbol or UnicodeCategory.PrivateUse)
                return false;
        }
        return true;
    }

    public static bool ContainsOnlyAllowedTitleCharacters(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return PlainTextTitleWhitelistRegex.IsMatch(text);
    }

    public static bool HasMeaningfulContent(string? text)
        => !string.IsNullOrWhiteSpace(text) && MeaningfulCharRegex.IsMatch(text);

    public static bool BeValidHttpUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        var trimmed = url.Trim();
        if (trimmed.Length > MaxCoverImageUrlLength) return false;
        if (trimmed.Any(char.IsWhiteSpace)) return false;
        if (!NotContainControlCharacters(trimmed, allowNewLines: false)) return false;
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return false;
        if (string.IsNullOrWhiteSpace(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo)) return false;

        var host = uri.Host.Trim().ToLowerInvariant();
        if (host is "localhost" or "127.0.0.1" or "0.0.0.0" or "169.254.169.254" or "::1" or "[::1]")
            return false;
        if (host.StartsWith("127.") || host.EndsWith(".localhost"))
            return false;

        return true;
    }

    public static bool IsTitleValid(string? title, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(title))
        {
            error = "Article title is required.";
            return false;
        }

        if (!NotContainControlCharacters(title, allowNewLines: false))
        {
            error = "Article title must not contain control characters or line breaks.";
            return false;
        }

        if (!NotContainInvisibleOrEmojiCharacters(title))
        {
            error = "Article title must not contain emojis or invisible format characters.";
            return false;
        }

        if (!NotContainHtmlOrScript(title))
        {
            error = "Article title must not contain HTML tags or script injection patterns.";
            return false;
        }

        if (!NotContainDangerousSqlKeywords(title))
        {
            error = "Article title contains disallowed SQL injection patterns.";
            return false;
        }

        var normalized = NormalizeSingleLine(title);
        if (normalized.Length < MinTitleLength)
        {
            error = $"Article title must be at least {MinTitleLength} characters.";
            return false;
        }

        if (normalized.Length > MaxTitleLength)
        {
            error = $"Article title must not exceed {MaxTitleLength} characters.";
            return false;
        }

        if (!HasMeaningfulContent(normalized) || !ContainsOnlyAllowedTitleCharacters(normalized))
        {
            error = "Article title contains disallowed special characters.";
            return false;
        }

        return true;
    }

    public static bool IsSummaryValid(string? summary, out string error)
    {
        error = string.Empty;
        if (summary is null) return true;

        if (summary.Length > 0 && string.IsNullOrWhiteSpace(summary))
        {
            error = "Article summary cannot consist only of whitespace.";
            return false;
        }

        var trimmed = summary.Trim();
        if (trimmed.Length == 0) return true;

        if (trimmed.Length > MaxSummaryLength)
        {
            error = $"Article summary must not exceed {MaxSummaryLength} characters.";
            return false;
        }

        if (!NotContainControlCharacters(trimmed, allowNewLines: true) || !NotContainInvisibleOrEmojiCharacters(trimmed))
        {
            error = "Article summary must not contain emojis or invalid control characters.";
            return false;
        }

        if (!NotContainHtmlOrScript(trimmed))
        {
            error = "Article summary must not contain HTML tags or script injection patterns.";
            return false;
        }

        if (!NotContainDangerousSqlKeywords(trimmed))
        {
            error = "Article summary contains disallowed SQL injection patterns.";
            return false;
        }

        return true;
    }

    public static bool IsRawContentValid(string? content, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(content))
        {
            error = "Article content is required.";
            return false;
        }

        if (Encoding.UTF8.GetByteCount(content) > MaxContentBytes)
        {
            error = $"Content must be at most {MaxContentBytes} UTF-8 bytes.";
            return false;
        }

        if (!NotContainControlCharacters(content, allowNewLines: true))
        {
            error = "Content contains invalid control characters.";
            return false;
        }

        if (!NotContainDangerousSqlKeywords(content))
        {
            error = "Content contains disallowed SQL injection patterns.";
            return false;
        }

        return true;
    }

    public static bool IsCoverImageUrlValid(string? coverImageUrl, out string error)
    {
        error = string.Empty;
        if (coverImageUrl is null || coverImageUrl.Length == 0) return true;

        if (string.IsNullOrWhiteSpace(coverImageUrl))
        {
            error = "CoverImageUrl cannot consist only of whitespace.";
            return false;
        }

        if (!BeValidHttpUrl(coverImageUrl))
        {
            error = "CoverImageUrl must be a valid public HTTP(S) URL without credentials.";
            return false;
        }

        return true;
    }

    public static bool IsStatusValid(string? status, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(status) || !AllowedStatuses.Contains(status.Trim()))
        {
            error = "Status must be 'DRAFT' or 'PUBLISHED'.";
            return false;
        }
        return true;
    }

    public static bool IsArticleTypeValid(string? articleType, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(articleType) || !AllowedArticleTypes.Contains(articleType.Trim()))
        {
            error = "ArticleType must be 'ARTICLE', 'CAREER_ARTICLE', or 'INDUSTRY_ARTICLE'.";
            return false;
        }
        return true;
    }

    public static bool AreSemanticTagsValid(long[]? semanticTagIds, out string error)
    {
        error = string.Empty;
        if (semanticTagIds is null || semanticTagIds.Length == 0) return true;

        if (semanticTagIds.Length > MaxSemanticTagsCount || semanticTagIds.Any(id => id <= 0) || semanticTagIds.Distinct().Count() != semanticTagIds.Length)
        {
            error = "Provide at most 10 distinct positive SemanticTagIds.";
            return false;
        }

        return true;
    }
}

