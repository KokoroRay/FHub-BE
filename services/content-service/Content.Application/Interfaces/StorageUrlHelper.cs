using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Content.Application.Interfaces;

// Lớp tiện ích trích xuất khóa lưu trữ (storage key) từ URL media hoặc nội dung Markdown.
public static class StorageUrlHelper
{
    // Chuẩn hóa và tách storage key từ URL hoặc key thô; trả về null nếu chứa đường dẫn không an toàn.
    public static string? ExtractStorageKey(string? urlOrKey)
    {
        if (string.IsNullOrWhiteSpace(urlOrKey)) return null;

        var clean = urlOrKey.Trim();

        if (Uri.TryCreate(clean, UriKind.Absolute, out var uri))
        {
            clean = Uri.UnescapeDataString(uri.AbsolutePath);
        }

        clean = clean.TrimStart('/');
        const string mediaPrefix = "api/content/media/";
        if (clean.StartsWith(mediaPrefix, StringComparison.OrdinalIgnoreCase))
        {
            clean = clean[mediaPrefix.Length..];
        }

        // Chặn đường dẫn leo thang thư mục (path traversal)
        if (clean.Contains("..")) return null;

        return string.IsNullOrWhiteSpace(clean) ? null : clean;
    }

    // Trích xuất danh sách duy nhất các storage key từ các thẻ ảnh Markdown ![alt](url).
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
