using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Taxonomy.Application.Common;

/// <summary>
/// Helper to normalize semantic tag names into URL-friendly, unique slug identifiers.
/// Examples:
/// "C#" -> "c-sharp"
/// "C++" -> "c-plus-plus"
/// "Microservices Architecture" -> "microservices-architecture"
/// ".NET Core" -> "dot-net-core"
/// "Cấu trúc dữ liệu" -> "cau-truc-du-lieu"
/// </summary>
public static class TagNormalizationHelper
{
    private static readonly Regex MultipleHyphensRegex = new(@"[-]+", RegexOptions.Compiled);
    private static readonly Regex InvalidCharsRegex = new(@"[^a-z0-9\-]", RegexOptions.Compiled);

    public static string Normalize(string rawTagName)
    {
        if (string.IsNullOrWhiteSpace(rawTagName))
            return string.Empty;

        var text = rawTagName.Trim();

        // 1. Specific popular programming language / framework aliases
        text = text.Replace("C#", "c-sharp", StringComparison.OrdinalIgnoreCase);
        text = text.Replace("C++", "c-plus-plus", StringComparison.OrdinalIgnoreCase);
        text = text.Replace("F#", "f-sharp", StringComparison.OrdinalIgnoreCase);
        text = text.Replace(".NET", "dot-net", StringComparison.OrdinalIgnoreCase);

        // 2. Remove Vietnamese and Unicode diacritics
        text = RemoveDiacritics(text);

        // 3. Lowercase
        text = text.ToLowerInvariant();

        // 4. Replace whitespace, underscores, dots, slashes with hyphens
        text = Regex.Replace(text, @"[\s_./\\]+", "-");

        // 5. Remove any character that is not alphanumeric or hyphen
        text = InvalidCharsRegex.Replace(text, string.Empty);

        // 6. Collapse multiple consecutive hyphens into a single hyphen
        text = MultipleHyphensRegex.Replace(text, "-");

        // 7. Trim leading and trailing hyphens
        text = text.Trim('-');

        return text;
    }

    private static string RemoveDiacritics(string text)
    {
        var normalizedString = text.Normalize(NormalizationForm.FormD);
        var stringBuilder = new StringBuilder(capacity: normalizedString.Length);

        foreach (var c in normalizedString)
        {
            var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
            if (unicodeCategory != UnicodeCategory.NonSpacingMark)
            {
                // Special handling for Vietnamese 'đ' / 'Đ'
                if (c == 'đ' || c == 'Đ')
                {
                    stringBuilder.Append('d');
                }
                else
                {
                    stringBuilder.Append(c);
                }
            }
        }

        return stringBuilder.ToString().Normalize(NormalizationForm.FormC);
    }
}
