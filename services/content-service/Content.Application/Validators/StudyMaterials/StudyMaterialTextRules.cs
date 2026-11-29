using System.Globalization;
using System.Text.RegularExpressions;

namespace Content.Application.Validators.StudyMaterials;

// Tập hợp quy tắc kiểm tra văn bản, URL chống SSRF, phần mở rộng và magic bytes tệp tài liệu học tập.
public static class StudyMaterialTextRules
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(250);

    private static readonly Regex HtmlTagRegex =
        new(@"<\s*/?\s*[a-zA-Z!?][^>]*>", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex ScriptInjectionRegex =
        new(@"(javascript\s*:|vbscript\s*:|data\s*:\s*text/html)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex PlainTextWhitelistRegex =
        new(@"^[\p{L}\p{M}\p{N} .,\-–—_:()\[\]'""?!/\\+&#%@~=*;]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex MeaningfulCharRegex =
        new(@"[\p{L}\p{N}]", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex MultiWhitespaceRegex =
        new(@"\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex SqlInjectionKeywordsRegex =
        new(@"(\b(DROP\s+TABLE|ALTER\s+TABLE|TRUNCATE\s+TABLE|EXEC(\s+xp_)?|UNION\s+ALL\s+SELECT|UNION\s+SELECT)\b|'\s*OR\s*('?[0-9a-zA-Z]+'?\s*=\s*'?[0-9a-zA-Z]+'|1\s*=\s*1)|;\s*--)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);

    public const string AllowedPlainTextCharactersDescription =
        "letters, digits, spaces and punctuation (. , - _ : ( ) [ ] ' \" ? ! / \\ + & # % @ ~ = * ;)";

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
            if (!allowFormatCharacters && char.GetUnicodeCategory(c) == UnicodeCategory.Format) return false;
        }
        return true;
    }

    public static bool ContainsOnlyAllowedPlainTextCharacters(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return PlainTextWhitelistRegex.IsMatch(text);
    }

    public static bool NotContainDangerousSqlKeywords(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        return !SqlInjectionKeywordsRegex.IsMatch(text);
    }

    public static bool HasMeaningfulContent(string? text)
        => !string.IsNullOrWhiteSpace(text) && MeaningfulCharRegex.IsMatch(text);

    public static bool BeValidHttpUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        var trimmed = url.Trim();
        if (trimmed.Any(char.IsWhiteSpace)) return false;
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return false;
        if (string.IsNullOrWhiteSpace(uri.Host)) return false;

        // Bảo vệ chống SSRF: từ chối địa chỉ loopback, link-local và broadcast
        var host = uri.Host.Trim().ToLowerInvariant();
        if (host is "localhost" or "127.0.0.1" or "0.0.0.0" or "169.254.169.254" or "::1") return false;
        if (host.StartsWith("127.") || host.EndsWith(".localhost")) return false;

        return true;
    }

    public static string EscapeLikePattern(string input)
        => input.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    public static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".docx", ".doc", ".pptx", ".ppt", ".xlsx", ".xls", ".txt", ".zip", ".rar", ".7z",
        ".cs", ".java", ".py", ".cpp", ".c", ".sql", ".json", ".md"
    };

    public static readonly HashSet<string> BlockedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".bat", ".cmd", ".sh", ".ps1", ".dll", ".so", ".bin",
        ".vbs", ".js", ".php", ".asp", ".aspx", ".html", ".htm",
        ".msi", ".jar", ".scr", ".cgi", ".pif", ".application", ".gadget"
    };

    public const long MaxFileSizeBytes = 50 * 1024 * 1024; // 50 MB
    public const int MaxFilesPerUpload = 10;
    public const long MaxTotalUploadSizeBytes = 200 * 1024 * 1024; // 200 MB

    public static bool IsAllowedExtension(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return false;
        var ext = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(ext)) return false;
        return AllowedExtensions.Contains(ext) && !BlockedExtensions.Contains(ext);
    }

    public static bool ValidateFileMagicBytes(byte[] headerBytes, string fileName)
    {
        if (headerBytes.Length == 0) return false;
        var ext = Path.GetExtension(fileName).ToLowerInvariant();

        return ext switch
        {
            ".pdf" => headerBytes.Length >= 4 &&
                      headerBytes[0] == 0x25 && headerBytes[1] == 0x50 &&
                      headerBytes[2] == 0x44 && headerBytes[3] == 0x46, // %PDF
            ".docx" or ".pptx" or ".xlsx" or ".zip" => headerBytes.Length >= 4 &&
                      headerBytes[0] == 0x50 && headerBytes[1] == 0x4B &&
                      headerBytes[2] == 0x03 && headerBytes[3] == 0x04, // PK\x03\x04
            ".doc" or ".ppt" or ".xls" => headerBytes.Length >= 8 &&
                      headerBytes[0] == 0xD0 && headerBytes[1] == 0xCF &&
                      headerBytes[2] == 0x11 && headerBytes[3] == 0xE0 &&
                      headerBytes[4] == 0xA1 && headerBytes[5] == 0xB1 &&
                      headerBytes[6] == 0x1A && headerBytes[7] == 0xE1, // Tệp nhị phân OLE Office cũ
            ".rar" => headerBytes.Length >= 4 &&
                      headerBytes[0] == 0x52 && headerBytes[1] == 0x61 &&
                      headerBytes[2] == 0x72 && headerBytes[3] == 0x21, // Rar!
            ".7z" => headerBytes.Length >= 4 &&
                     headerBytes[0] == 0x37 && headerBytes[1] == 0x7A &&
                     headerBytes[2] == 0xBC && headerBytes[3] == 0xAF, // 7z
            ".txt" or ".cs" or ".java" or ".py" or ".cpp" or ".c" or ".sql" or ".json" or ".md" => !headerBytes.Contains((byte)0), // Văn bản thuần không được chứa byte null
            _ => false
        };
    }
}

