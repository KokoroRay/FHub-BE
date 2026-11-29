using System.Globalization;
using System.Text.RegularExpressions;

namespace Content.Application.Validators.Workflows;

// Tập hợp quy tắc chuẩn hóa và kiểm tra văn bản tĩnh cho bài viết quy trình (Workflow).
public static class WorkflowTextRules
{
    public const int MinTitleLength = 3;
    public const int MaxTitleLength = 300;
    public const int MaxSummaryLength = 1000;
    public const int MinStepTitleLength = 2;
    public const int MaxStepTitleLength = 300;
    public const int MinStepContentLength = 2;
    public const int MaxStepContentLength = 10_000;
    public const int MaxMediaUrlLength = 1000;
    public const int MaxStepsCount = 50;
    public const int MaxSemanticTagsCount = 10;

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(250);

    private static readonly Regex MultiWhitespaceRegex =
        new(@"\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex FencedCodeBlockRegex =
        new(@"```[\s\S]*?```", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex HtmlTagRegex =
        new(@"<\s*/?\s*[a-zA-Z!?][^>]*>", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex ScriptInjectionRegex =
        new(@"(javascript\s*:|vbscript\s*:|data\s*:\s*text/html|on[a-z]{2,}\s*=)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex SqlInjectionKeywordsRegex =
        new(@"(\b(DROP\s+TABLE|ALTER\s+TABLE|TRUNCATE\s+TABLE|DELETE\s+FROM|INSERT\s+INTO|EXEC(\s+xp_)?|UNION\s+ALL\s+SELECT|UNION\s+SELECT)\b|'\s*OR\s*('?[0-9a-zA-Z]+'?\s*=\s*'?[0-9a-zA-Z]+'|1\s*=\s*1)|--\s*$|;\s*--|/\*[\s\S]*?\*/)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);

    // Chỉ cho phép chữ Unicode, số, dấu gạch nối, khoảng trắng và dấu câu kỹ thuật an toàn; chặn ký tự đặc biệt và emoji.
    private static readonly Regex PlainTextTitleWhitelistRegex =
        new(@"^[\p{L}\p{M}\p{N}\p{Pd} .,_:()'""?!/\\+&#%]+$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex MeaningfulCharRegex =
        new(@"[\p{L}\p{N}]", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly HashSet<string> AllowedStatuses =
        new(StringComparer.OrdinalIgnoreCase) { "DRAFT", "PUBLISHED" };

    // --- Chuẩn hóa ---

    // Gộp nhiều khoảng trắng liên tiếp thành một dấu cách và cắt khoảng trắng hai đầu.
    public static string NormalizeSingleLine(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        return MultiWhitespaceRegex.Replace(value.Trim(), " ");
    }

    // --- Kiểm tra bảo mật & ký tự ---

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
            {
                // Không cho phép cặp ký tự surrogate ngoài BMP (bao gồm emoji) trong văn bản quy trình
                return false;
            }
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
        if (trimmed.Length > MaxMediaUrlLength) return false;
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

    // --- Kiểm tra tiêu đề ---

    public static bool IsTitleValid(string? title, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(title))
        {
            error = "Workflow title is required.";
            return false;
        }

        if (!NotContainControlCharacters(title, allowNewLines: false))
        {
            error = "Workflow title must not contain control characters or line breaks.";
            return false;
        }

        if (!NotContainInvisibleOrEmojiCharacters(title))
        {
            error = "Workflow title must not contain emojis or invisible format characters.";
            return false;
        }

        if (!NotContainHtmlOrScript(title))
        {
            error = "Workflow title must not contain HTML tags or script injection patterns.";
            return false;
        }

        if (!NotContainDangerousSqlKeywords(title))
        {
            error = "Workflow title contains disallowed SQL injection patterns.";
            return false;
        }

        var normalized = NormalizeSingleLine(title);
        if (normalized.Length < MinTitleLength)
        {
            error = $"Workflow title must be at least {MinTitleLength} characters.";
            return false;
        }

        if (normalized.Length > MaxTitleLength)
        {
            error = $"Workflow title must not exceed {MaxTitleLength} characters.";
            return false;
        }

        if (!HasMeaningfulContent(normalized))
        {
            error = "Workflow title must contain at least one letter or digit.";
            return false;
        }

        if (!ContainsOnlyAllowedTitleCharacters(normalized))
        {
            error = "Workflow title contains disallowed special characters.";
            return false;
        }

        return true;
    }

    // --- Kiểm tra tóm tắt ---

    public static bool IsSummaryValid(string? summary, out string error)
    {
        error = string.Empty;
        if (summary is null) return true; // Không bắt buộc

        if (summary.Length > 0 && string.IsNullOrWhiteSpace(summary))
        {
            error = "Workflow summary cannot consist only of whitespace.";
            return false;
        }

        var trimmed = summary.Trim();
        if (trimmed.Length == 0) return true;

        if (trimmed.Length > MaxSummaryLength)
        {
            error = $"Workflow summary must not exceed {MaxSummaryLength} characters.";
            return false;
        }

        if (!NotContainControlCharacters(trimmed, allowNewLines: true))
        {
            error = "Workflow summary contains invalid control characters.";
            return false;
        }

        if (!NotContainInvisibleOrEmojiCharacters(trimmed))
        {
            error = "Workflow summary must not contain emojis or invisible format characters.";
            return false;
        }

        if (!NotContainHtmlOrScript(trimmed))
        {
            error = "Workflow summary must not contain HTML tags or script injection patterns.";
            return false;
        }

        if (!NotContainDangerousSqlKeywords(trimmed))
        {
            error = "Workflow summary contains disallowed SQL injection patterns.";
            return false;
        }

        return true;
    }

    // --- Kiểm tra Status, CourseId, SemanticTagIds ---

    public static bool IsStatusValid(string? status, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(status))
        {
            error = "Workflow status is required.";
            return false;
        }

        if (!AllowedStatuses.Contains(status.Trim()))
        {
            error = "Workflow status must be 'DRAFT' or 'PUBLISHED'.";
            return false;
        }

        return true;
    }

    public static bool IsCourseIdValid(long? courseId, out string error)
    {
        error = string.Empty;
        if (courseId.HasValue && courseId.Value <= 0)
        {
            error = "CourseId must be a positive integer greater than 0.";
            return false;
        }
        return true;
    }

    public static bool AreSemanticTagsValid(long[]? semanticTagIds, out string error)
    {
        error = string.Empty;
        if (semanticTagIds is null || semanticTagIds.Length == 0) return true;

        if (semanticTagIds.Length > MaxSemanticTagsCount)
        {
            error = $"Provide at most {MaxSemanticTagsCount} SemanticTagIds.";
            return false;
        }

        if (semanticTagIds.Any(id => id <= 0))
        {
            error = "All SemanticTagIds must be positive integers greater than 0.";
            return false;
        }

        if (semanticTagIds.Distinct().Count() != semanticTagIds.Length)
        {
            error = "SemanticTagIds must not contain duplicate values.";
            return false;
        }

        return true;
    }

    // --- Kiểm tra danh sách bước ---

    // Kiểm tra toàn bộ danh sách bước: từ 1 đến 50 bước, StepNumber duy nhất và tiêu đề/nội dung/mediaUrl hợp lệ.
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

        if (steps.Count > MaxStepsCount)
        {
            error = $"Workflow must not exceed {MaxStepsCount} steps.";
            return false;
        }

        var seenNumbers = new HashSet<int>();
        for (var i = 0; i < steps.Count; i++)
        {
            var (num, title, content, mediaUrl) = steps[i];

            if (num < 1 || num > MaxStepsCount)
            {
                error = $"Step at position {i + 1}: StepNumber must be between 1 and {MaxStepsCount}.";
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

            if (!NotContainControlCharacters(title, allowNewLines: false) || !NotContainInvisibleOrEmojiCharacters(title))
            {
                error = $"Step {num}: title contains invalid control characters or emojis.";
                return false;
            }

            if (!NotContainHtmlOrScript(title) || !NotContainDangerousSqlKeywords(title))
            {
                error = $"Step {num}: title contains disallowed HTML, script, or SQL injection patterns.";
                return false;
            }

            var normalizedStepTitle = NormalizeSingleLine(title);
            if (normalizedStepTitle.Length < MinStepTitleLength || normalizedStepTitle.Length > MaxStepTitleLength)
            {
                error = $"Step {num}: title must be between {MinStepTitleLength} and {MaxStepTitleLength} characters.";
                return false;
            }

            if (!HasMeaningfulContent(normalizedStepTitle) || !ContainsOnlyAllowedTitleCharacters(normalizedStepTitle))
            {
                error = $"Step {num}: title contains disallowed special characters.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(content))
            {
                error = $"Step {num}: content is required.";
                return false;
            }

            var trimmedContent = content.Trim();
            if (trimmedContent.Length < MinStepContentLength || trimmedContent.Length > MaxStepContentLength)
            {
                error = $"Step {num}: content must be between {MinStepContentLength} and {MaxStepContentLength} characters.";
                return false;
            }

            if (!HasMeaningfulContent(trimmedContent))
            {
                error = $"Step {num}: content must contain readable text.";
                return false;
            }

            if (!NotContainControlCharacters(trimmedContent, allowNewLines: true) || !NotContainInvisibleOrEmojiCharacters(trimmedContent))
            {
                error = $"Step {num}: content contains invalid control characters or emojis.";
                return false;
            }

            // Loại bỏ khối code Markdown (```...```) trước khi quét HTML/SQL injection
            // để cho phép đoạn mã hợp lệ như C #include <stdio.h>, C# List<T> hay hướng dẫn SQL.
            var proseContent = FencedCodeBlockRegex.Replace(trimmedContent, string.Empty);
            if (!NotContainHtmlOrScript(proseContent) || !NotContainDangerousSqlKeywords(proseContent))
            {
                error = $"Step {num}: content contains disallowed HTML, script, or SQL injection patterns.";
                return false;
            }

            if (mediaUrl is not null)
            {
                if (mediaUrl.Length > 0 && string.IsNullOrWhiteSpace(mediaUrl))
                {
                    error = $"Step {num}: mediaUrl cannot be whitespace only.";
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(mediaUrl))
                {
                    if (mediaUrl.Trim().Length > MaxMediaUrlLength)
                    {
                        error = $"Step {num}: mediaUrl must not exceed {MaxMediaUrlLength} characters.";
                        return false;
                    }

                    if (!BeValidHttpUrl(mediaUrl))
                    {
                        error = $"Step {num}: mediaUrl must be a valid public HTTP(S) URL without credentials.";
                        return false;
                    }
                }
            }
        }

        return true;
    }
}
