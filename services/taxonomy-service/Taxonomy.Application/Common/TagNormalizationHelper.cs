using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Taxonomy.Application.Common;

// Helper chuẩn hóa tên semantic tag thành slug thân thiện URL và duy nhất (vd: "C#" -> "c-sharp", "Cấu trúc dữ liệu" -> "cau-truc-du-lieu")
public static class TagNormalizationHelper
{
    private static readonly Regex MultipleHyphensRegex = new(@"[-]+", RegexOptions.Compiled);
    private static readonly Regex InvalidCharsRegex = new(@"[^a-z0-9\-]", RegexOptions.Compiled);

    // Chuẩn hóa chuỗi tên tag thô sang dạng slug chữ thường nối bằng dấu gạch ngang
    public static string Normalize(string rawTagName)
    {
        if (string.IsNullOrWhiteSpace(rawTagName))
            return string.Empty;

        var text = rawTagName.Trim();

        // 1. Thay thế bí danh các ngôn ngữ lập trình / framework phổ biến
        text = text.Replace("C#", "c-sharp", StringComparison.OrdinalIgnoreCase);
        text = text.Replace("C++", "c-plus-plus", StringComparison.OrdinalIgnoreCase);
        text = text.Replace("F#", "f-sharp", StringComparison.OrdinalIgnoreCase);
        text = text.Replace(".NET", "dot-net", StringComparison.OrdinalIgnoreCase);

        // 2. Loại bỏ dấu tiếng Việt và dấu Unicode
        text = RemoveDiacritics(text);

        // 3. Chuyển toàn bộ sang chữ thường
        text = text.ToLowerInvariant();

        // 4. Thay khoảng trắng, dấu gạch dưới, dấu chấm, dấu gạch chéo bằng dấu gạch ngang
        text = Regex.Replace(text, @"[\s_./\\]+", "-");

        // 5. Loại bỏ mọi ký tự không phải chữ cái, chữ số hoặc dấu gạch ngang
        text = InvalidCharsRegex.Replace(text, string.Empty);

        // 6. Gộp nhiều dấu gạch ngang liên tiếp thành một dấu duy nhất
        text = MultipleHyphensRegex.Replace(text, "-");

        // 7. Cắt bỏ dấu gạch ngang thừa ở đầu và cuối chuỗi
        text = text.Trim('-');

        return text;
    }

    // Loại bỏ dấu tiếng Việt và các ký tự dấu kết hợp trong chuỗi Unicode
    private static string RemoveDiacritics(string text)
    {
        var normalizedString = text.Normalize(NormalizationForm.FormD);
        var stringBuilder = new StringBuilder(capacity: normalizedString.Length);

        foreach (var c in normalizedString)
        {
            var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
            if (unicodeCategory != UnicodeCategory.NonSpacingMark)
            {
                // Xử lý riêng chữ 'đ' / 'Đ' trong tiếng Việt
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
