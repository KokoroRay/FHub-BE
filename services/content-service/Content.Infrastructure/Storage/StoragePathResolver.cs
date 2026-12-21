using System.Text.RegularExpressions;

namespace Content.Infrastructure.Storage;

// Tiện ích chuẩn hóa tên tệp, ánh xạ MIME type và sinh/trích xuất khóa lưu trữ (storage key).
public static class StoragePathResolver
{
    // Bảng ánh xạ phần mở rộng tệp sang Content-Type (MIME) chuẩn
    private static readonly Dictionary<string, string> MimeTypeMap = new(StringComparer.OrdinalIgnoreCase)
    {
        { ".jpg", "image/jpeg" },
        { ".jpeg", "image/jpeg" },
        { ".png", "image/png" },
        { ".webp", "image/webp" },
        { ".gif", "image/gif" },
        { ".svg", "image/svg+xml" },
        { ".pdf", "application/pdf" },
        { ".doc", "application/msword" },
        { ".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document" },
        { ".xls", "application/vnd.ms-excel" },
        { ".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" },
        { ".ppt", "application/vnd.ms-powerpoint" },
        { ".pptx", "application/vnd.openxmlformats-officedocument.presentationml.presentation" },
        { ".zip", "application/zip" },
        { ".rar", "application/x-rar-compressed" },
        { ".7z", "application/x-7z-compressed" },
        { ".txt", "text/plain" },
        { ".mp4", "video/mp4" }
    };

    // Làm sạch tên tệp, loại bỏ ký tự đặc biệt nhưng vẫn giữ chữ cái Unicode (tiếng Việt)
    public static string SanitizeFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return "unnamed_file";
        }

        var normalized = fileName.Replace('\\', '/');
        var rawName = Path.GetFileName(normalized);
        if (string.IsNullOrWhiteSpace(rawName))
        {
            return "unnamed_file";
        }

        var ext = Path.GetExtension(rawName);
        var nameWithoutExt = Path.GetFileNameWithoutExtension(rawName);

        // Giữ lại chữ cái (gồm Unicode tiếng Việt), chữ số, dấu chấm, gạch ngang và gạch dưới
        var cleanName = Regex.Replace(nameWithoutExt, @"[^\p{L}\p{N}.\-_]+", "_");
        cleanName = Regex.Replace(cleanName, @"\.{2,}", ".");
        cleanName = Regex.Replace(cleanName, @"_+", "_");
        cleanName = cleanName.Trim('_', '.');

        if (string.IsNullOrWhiteSpace(cleanName))
        {
            cleanName = "unnamed_file";
        }

        var cleanExt = Regex.Replace(ext, @"[^\p{L}\p{N}._-]+", "");

        return cleanName + cleanExt;
    }

    // Xác định MIME type từ header truyền vào hoặc suy luận theo phần mở rộng tệp
    public static string ResolveContentType(string fileName, string? providedContentType)
    {
        if (!string.IsNullOrWhiteSpace(providedContentType)
            && !providedContentType.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase))
        {
            return providedContentType;
        }

        var ext = Path.GetExtension(fileName);
        if (!string.IsNullOrEmpty(ext) && MimeTypeMap.TryGetValue(ext, out var mime))
        {
            return mime;
        }

        return "application/octet-stream";
    }

    // Sinh khóa lưu trữ duy nhất theo loại tài nguyên, phạm vi và dấu thời gian UTC
    public static string GenerateStorageKey(string resourceType, string originalFileName, string? scopeId = null)
    {
        var cleanName = SanitizeFileName(originalFileName);
        var ext = Path.GetExtension(cleanName).ToLowerInvariant();
        var nameWithoutExt = Path.GetFileNameWithoutExtension(cleanName);
        if (string.IsNullOrWhiteSpace(nameWithoutExt)) nameWithoutExt = "file";

        var now = DateTime.UtcNow;
        var yyyy = now.ToString("yyyy");
        var mm = now.ToString("MM");
        var timeStamp = now.ToString("yyyyMMddHHmmss");
        var shortGuid = Guid.NewGuid().ToString("N")[..8];
        var scope = string.IsNullOrWhiteSpace(scopeId) ? "global" : Regex.Replace(scopeId.Trim(), @"[^\w.-]", "_");

        var normalizedType = resourceType?.Trim().ToLowerInvariant() switch
        {
            "avatar" or "avatars" or "avt" => "avatars",
            "material" or "materials" or "studymaterial" or "studymaterials" => "materials",
            "question" or "questions" => "questions",
            "answer" or "answers" => "answers",
            "article" or "articles" or "cover" or "covers" => "articles",
            _ => "media"
        };

        return normalizedType switch
        {
            "avatars" => $"avatars/{scope}/avatar_{timeStamp}_{shortGuid}{ext}",
            "materials" => $"materials/{scope}/{yyyy}/{mm}/{timeStamp}_{shortGuid}_{nameWithoutExt}{ext}",
            "questions" => $"questions/{scope}/{yyyy}/{mm}/img_{timeStamp}_{shortGuid}{ext}",
            "answers" => $"answers/{scope}/{yyyy}/{mm}/img_{timeStamp}_{shortGuid}{ext}",
            "articles" => $"articles/{scope}/{yyyy}/{mm}/img_{timeStamp}_{shortGuid}{ext}",
            _ => $"media/{scope}/{yyyy}/{mm}/{timeStamp}_{shortGuid}_{nameWithoutExt}{ext}"
        };
    }

    // Trích xuất khóa lưu trữ tương đối từ URL đầy đủ hoặc chuỗi key, đồng thời chặn path traversal
    public static string? ExtractStorageKey(string? urlOrKey)
    {
        if (string.IsNullOrWhiteSpace(urlOrKey)) return null;

        var clean = urlOrKey.Trim();

        // Nếu là URL đầy đủ (vd: https://cdn.fhub.com.vn/questions/1/2026/11/...) thì lấy phần AbsolutePath
        if (Uri.TryCreate(clean, UriKind.Absolute, out var uri))
        {
            clean = Uri.UnescapeDataString(uri.AbsolutePath);
        }

        clean = clean.TrimStart('/');
        var mediaPrefix = "api/content/media/";
        if (clean.StartsWith(mediaPrefix, StringComparison.OrdinalIgnoreCase))
        {
            clean = clean[mediaPrefix.Length..];
        }

        // Ngăn chặn tấn công leo thang thư mục (directory traversal)
        if (clean.Contains("..")) return null;

        return string.IsNullOrWhiteSpace(clean) ? null : clean;
    }

    // Quét và trích xuất toàn bộ khóa lưu trữ ảnh từ nội dung Markdown
    public static List<string> ExtractStorageKeysFromMarkdown(string? markdown)
    {
        var keys = new List<string>();
        if (string.IsNullOrWhiteSpace(markdown)) return keys;

        var matches = Regex.Matches(markdown, @"!\[.*?\]\((.*?)\)");
        foreach (Match match in matches)
        {
            if (match.Groups.Count > 1)
            {
                var url = match.Groups[1].Value.Trim();
                var key = ExtractStorageKey(url);
                if (!string.IsNullOrWhiteSpace(key) && !keys.Contains(key))
                {
                    keys.Add(key);
                }
            }
        }
        return keys;
    }
}
