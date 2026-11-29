using System.Text.RegularExpressions;

namespace Content.Application.Validators.CourseReviews;

// Tập hợp quy tắc chuẩn hóa và kiểm tra văn bản an toàn cho đánh giá môn học.
public static class CourseReviewTextRules
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(250);

    private static readonly Regex HtmlTagRegex =
        new(@"<\s*/?\s*[a-zA-Z!?][^>]*>", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex ScriptInjectionRegex =
        new(@"(javascript\s*:|vbscript\s*:|data\s*:\s*text/html)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex SemesterCodeRegex =
        new(@"^[A-Za-z0-9_\-]{2,20}$", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex MultiWhitespaceRegex =
        new(@"[ \t]+", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    public static string NormalizeSingleLine(string? text)
        => string.IsNullOrWhiteSpace(text) ? string.Empty : MultiWhitespaceRegex.Replace(text.Trim(), " ");

    public static bool NotContainHtmlOrScript(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !HtmlTagRegex.IsMatch(text) && !ScriptInjectionRegex.IsMatch(text);
    }

    public static bool NotContainControlCharacters(string? text, bool allowNewLines)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !text.Any(c => char.IsControl(c) && !(allowNewLines && (c == '\r' || c == '\n' || c == '\t')));
    }

    public static bool IsValidSemesterCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return false;
        return SemesterCodeRegex.IsMatch(code.Trim());
    }
}
