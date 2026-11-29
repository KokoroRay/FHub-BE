namespace Content.Application.Validators.Series;

// Tập hợp các quy tắc chuẩn hóa và kiểm tra hợp lệ cho các trường văn bản của chuỗi bài viết (Series).
public static class SeriesTextRules
{
    private static readonly HashSet<string> ValidStatuses =
        new(StringComparer.OrdinalIgnoreCase) { "DRAFT", "PUBLISHED" };

    private static readonly HashSet<string> ValidContentTypes =
        new(StringComparer.OrdinalIgnoreCase) { "ARTICLE", "WORKFLOW", "QUESTION" };

    // Gộp nhiều khoảng trắng liên tiếp thành một dấu cách và cắt khoảng trắng hai đầu.
    public static string NormalizeSingleLine(string input) =>
        System.Text.RegularExpressions.Regex.Replace(input.Trim(), @"\s+", " ");

    // Kiểm tra và chuẩn hóa tiêu đề chuỗi bài viết.
    public static bool IsTitleValid(string raw, out string error)
    {
        var title = NormalizeSingleLine(raw);
        if (string.IsNullOrWhiteSpace(title))
        {
            error = "Series title cannot be blank.";
            return false;
        }
        if (title.Length > 300)
        {
            error = "Series title must not exceed 300 characters.";
            return false;
        }
        error = string.Empty;
        return true;
    }

    // Kiểm tra chuỗi trạng thái hợp lệ của Series (DRAFT hoặc PUBLISHED).
    public static bool IsStatusValid(string raw, out string error)
    {
        if (ValidStatuses.Contains(raw))
        {
            error = string.Empty;
            return true;
        }
        error = "Series status must be DRAFT or PUBLISHED.";
        return false;
    }

    // Kiểm tra loại nội dung hợp lệ của mục trong Series (ARTICLE, WORKFLOW hoặc QUESTION).
    public static bool IsContentTypeValid(string raw, out string error)
    {
        if (ValidContentTypes.Contains(raw.Trim().ToUpperInvariant()))
        {
            error = string.Empty;
            return true;
        }
        error = "Content type must be ARTICLE, WORKFLOW, or QUESTION.";
        return false;
    }
}
