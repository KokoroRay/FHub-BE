using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace Governance.Application.Validators.SupportTickets;

/// <summary>
/// Bộ quy tắc kiểm tra/chuẩn hoá văn bản dùng chung cho các validator và handler Support Ticket.
/// Tất cả Regex đều có timeout để chống ReDoS.
/// </summary>
public static class SupportTicketTextRules
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(250);

    private static readonly Regex HtmlTagRegex =
        new(@"<\s*/?\s*[a-zA-Z!?][^>]*>", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex ScriptInjectionRegex =
        new(@"(javascript\s*:|vbscript\s*:|data\s*:\s*text/html)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);

    /// <summary>
    /// Whitelist cho Subject / SearchTerm: chữ (kể cả tiếng Việt có dấu), dấu kết hợp, số, khoảng trắng
    /// và các dấu câu cơ bản . , - _ : ( ) ' " ? ! /
    /// </summary>
    private static readonly Regex PlainTextWhitelistRegex =
        new(@"^[\p{L}\p{M}\p{N} .,\-_:()'""?!/]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex MeaningfulCharRegex =
        new(@"[\p{L}\p{N}]", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex MultiWhitespaceRegex =
        new(@"\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    public const string AllowedPlainTextCharactersDescription =
        "letters, digits, spaces and the characters . , - _ : ( ) ' \" ? ! /";

    /// <summary>Trim + gộp mọi chuỗi khoảng trắng liên tiếp thành 1 dấu cách.</summary>
    public static string NormalizeSingleLine(string? text)
        => string.IsNullOrWhiteSpace(text) ? string.Empty : MultiWhitespaceRegex.Replace(text.Trim(), " ");

    /// <summary>Chuẩn hoá giá trị kiểu mã (Category/Status/Priority): trim + UPPER invariant.</summary>
    public static string NormalizeCode(string? value)
        => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();

    public static bool NotContainHtmlOrScript(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !HtmlTagRegex.IsMatch(text) && !ScriptInjectionRegex.IsMatch(text);
    }

    /// <summary>Không chứa ký tự điều khiển (trừ \r \n \t khi cho phép nhiều dòng).</summary>
    public static bool NotContainControlCharacters(string? text, bool allowNewLines)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !text.Any(c => char.IsControl(c) && !(allowNewLines && (c == '\r' || c == '\n' || c == '\t')));
    }

    /// <summary>
    /// Không chứa ký tự Unicode không hợp lệ (surrogate lẻ) và — trừ khi cho phép — ký tự định dạng vô hình (zero-width, RTL override...).
    /// </summary>
    public static bool NotContainInvisibleOrInvalidCharacters(string? text, bool allowFormatCharacters = false)
    {
        if (string.IsNullOrEmpty(text)) return true;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 >= text.Length || !char.IsLowSurrogate(text[i + 1])) return false;
                i++;
                continue;
            }
            if (char.IsLowSurrogate(c)) return false;
            if (!allowFormatCharacters
                && char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format) return false;
        }
        return true;
    }

    public static bool ContainsOnlyAllowedPlainTextCharacters(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return PlainTextWhitelistRegex.IsMatch(text);
    }

    private static readonly Regex SqlInjectionKeywordsRegex =
        new(@"(\b(DROP\s+TABLE|ALTER\s+TABLE|TRUNCATE\s+TABLE|EXEC(\s+xp_)?|UNION\s+ALL\s+SELECT|UNION\s+SELECT)\b|'\s*OR\s*('?[0-9a-zA-Z]+'?\s*=\s*'?[0-9a-zA-Z]+'|1\s*=\s*1)|;\s*--)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);

    public static bool NotContainDangerousSqlKeywords(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !SqlInjectionKeywordsRegex.IsMatch(text);
    }

    /// <summary>Phải có ít nhất 1 chữ cái hoặc chữ số (không được toàn ký tự đặc biệt).</summary>
    public static bool HasMeaningfulContent(string? text)
        => !string.IsNullOrWhiteSpace(text) && MeaningfulCharRegex.IsMatch(text);

    public static bool BeValidHttpUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return true;
        var trimmed = url.Trim();
        if (trimmed.Any(char.IsWhiteSpace)) return false;
        return Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
               && !string.IsNullOrWhiteSpace(uri.Host);
    }

    /// <summary>Escape ký tự wildcard của LIKE/ILIKE (\, %, _) để tìm kiếm theo đúng chuỗi người dùng nhập.</summary>
    public static string EscapeLikePattern(string input)
        => input.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
