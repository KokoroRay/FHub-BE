using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace Governance.Application.Validators.SupportTickets;

// Bộ quy tắc kiểm tra và chuẩn hóa văn bản dùng chung cho validator/handler phiếu hỗ trợ (có timeout chống ReDoS).
public static class SupportTicketTextRules
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(250);

    private static readonly Regex HtmlTagRegex =
        new(@"<\s*/?\s*[a-zA-Z!?][^>]*>", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex ScriptInjectionRegex =
        new(@"(javascript\s*:|vbscript\s*:|data\s*:\s*text/html)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);

    // Whitelist ký tự cho tiêu đề/từ khóa tìm kiếm: chữ (có dấu), số, khoảng trắng và dấu câu cơ bản.
    private static readonly Regex PlainTextWhitelistRegex =
        new(@"^[\p{L}\p{M}\p{N} .,\-_:()'""?!/]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex MeaningfulCharRegex =
        new(@"[\p{L}\p{N}]", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex MultiWhitespaceRegex =
        new(@"\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    public const string AllowedPlainTextCharactersDescription =
        "letters, digits, spaces and the characters . , - _ : ( ) ' \" ? ! /";

    // Cắt khoảng trắng đầu/cuối và gộp nhiều khoảng trắng liên tiếp thành một dấu cách.
    public static string NormalizeSingleLine(string? text)
        => string.IsNullOrWhiteSpace(text) ? string.Empty : MultiWhitespaceRegex.Replace(text.Trim(), " ");

    // Chuẩn hóa giá trị mã (Category/Status/Priority) về dạng in hoa không khoảng trắng thừa.
    public static string NormalizeCode(string? value)
        => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();

    // Kiểm tra văn bản không chứa thẻ HTML/XML hoặc chuỗi chèn mã script.
    public static bool NotContainHtmlOrScript(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !HtmlTagRegex.IsMatch(text) && !ScriptInjectionRegex.IsMatch(text);
    }

    // Kiểm tra không chứa ký tự điều khiển (trừ \r, \n, \t khi cho phép nhiều dòng).
    public static bool NotContainControlCharacters(string? text, bool allowNewLines)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !text.Any(c => char.IsControl(c) && !(allowNewLines && (c == '\r' || c == '\n' || c == '\t')));
    }

    // Kiểm tra không chứa surrogate Unicode lỗi hoặc ký tự định dạng vô hình (zero-width, RTL override...).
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

    // Kiểm tra chuỗi chỉ gồm các ký tự văn bản thuần nằm trong whitelist.
    public static bool ContainsOnlyAllowedPlainTextCharacters(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return PlainTextWhitelistRegex.IsMatch(text);
    }

    private static readonly Regex SqlInjectionKeywordsRegex =
        new(@"(\b(DROP\s+TABLE|ALTER\s+TABLE|TRUNCATE\s+TABLE|EXEC(\s+xp_)?|UNION\s+ALL\s+SELECT|UNION\s+SELECT)\b|'\s*OR\s*('?[0-9a-zA-Z]+'?\s*=\s*'?[0-9a-zA-Z]+'|1\s*=\s*1)|;\s*--)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);

    // Kiểm tra văn bản không chứa mẫu từ khóa SQL injection nguy hiểm.
    public static bool NotContainDangerousSqlKeywords(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !SqlInjectionKeywordsRegex.IsMatch(text);
    }

    // Kiểm tra nội dung có ít nhất một chữ cái hoặc chữ số (không toàn ký tự đặc biệt).
    public static bool HasMeaningfulContent(string? text)
        => !string.IsNullOrWhiteSpace(text) && MeaningfulCharRegex.IsMatch(text);

    // Kiểm tra URL tuyệt đối hợp lệ dùng giao thức HTTP hoặc HTTPS.
    public static bool BeValidHttpUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return true;
        var trimmed = url.Trim();
        if (trimmed.Any(char.IsWhiteSpace)) return false;
        return Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
               && !string.IsNullOrWhiteSpace(uri.Host);
    }

    // Thoát ký tự wildcard của LIKE/ILIKE (\, %, _) để tìm kiếm chính xác theo chuỗi người dùng nhập.
    public static string EscapeLikePattern(string input)
        => input.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
