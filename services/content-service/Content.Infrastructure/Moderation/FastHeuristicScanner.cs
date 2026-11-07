using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Content.Infrastructure.Moderation;

public sealed class FastScanResult
{
    public bool IsFlagged { get; init; }
    public bool IsSevere { get; init; }
    public string? MatchedPattern { get; init; }
    public string Category { get; init; } = "CLEAN";
    public string Reason { get; init; } = string.Empty;
}

public static class FastHeuristicScanner
{
    // Severe keywords: pornography, anti-state/extremism, drug trade, heavy insults
    private static readonly string[] SevereKeywords =
    {
        "đụ má", "đụ mẹ", "địt mẹ", "địt cụ", "cặc", "lồn", "buồi", "thủ dâm",
        "hiếp dâm", "ấu dâm", "phản động", "chống phá", "mua ma túy", "bán cần sa",
        "thuốc lắc", "cờ bạc online", "đá gà trực tuyến", "đánh sập", "khủng bố"
    };

    // Suspicious keywords: harassment, offensive, university defamation, borderline spam
    private static readonly string[] SuspiciousKeywords =
    {
        "đồ ngu", "thằng chó", "con đĩ", "đồ óc chó", "ngu vcl", "dốt nát",
        "cút đi", "mẹ mày", "chết đi", "lừa đảo", "scam", "bùng kèo", "vay tiền nóng",
        "bán acc", "mua đồ án", "làm thuê đồ án", "hack điểm", "gian lận thi",
        "bao điểm", "chạy điểm"
    };

    // Regex to match teencode variations like: d.u, d_m, d.k.m, l.o.n, c.a.c
    private static readonly Regex TeencodeRegex = new(
        @"(?i)\b(d[._\s-]*m|d[._\s-]*k[._\s-]*m|c[._\s-]*[aàáảãạâầấẩẫậăằắẳẵặ][._\s-]*c|l[._\s-]*[oòóỏõọôồốổỗộơờớởỡợ][._\s-]*n|v[._\s-]*c[._\s-]*l|d[._\s-]*[iìíỉĩị][._\s-]*t)\b",
        RegexOptions.Compiled);

    public static FastScanResult ScanText(string? title, string? content)
    {
        var combined = $"{title ?? ""} {content ?? ""}".Trim();
        if (string.IsNullOrWhiteSpace(combined))
        {
            return new FastScanResult { IsFlagged = false };
        }

        var normalized = NormalizeText(combined);

        // 1. Check Severe Keywords
        foreach (var keyword in SevereKeywords)
        {
            if (normalized.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                return new FastScanResult
                {
                    IsFlagged = true,
                    IsSevere = true,
                    MatchedPattern = keyword,
                    Category = "SEVERE_VULGARITY",
                    Reason = $"Phát hiện từ khóa vi phạm tiêu chuẩn nghiêm trọng: '{keyword}'"
                };
            }
        }

        // 2. Check Teencode Regex
        var match = TeencodeRegex.Match(combined);
        if (match.Success)
        {
            return new FastScanResult
            {
                IsFlagged = true,
                IsSevere = false,
                MatchedPattern = match.Value,
                Category = "SUSPICIOUS_TEENCODE",
                Reason = $"Phát hiện từ ngữ viết tắt hoặc biến thể nhạy cảm: '{match.Value}'"
            };
        }

        // 3. Check Suspicious Keywords
        foreach (var keyword in SuspiciousKeywords)
        {
            if (normalized.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                return new FastScanResult
                {
                    IsFlagged = true,
                    IsSevere = false,
                    MatchedPattern = keyword,
                    Category = "SUSPICIOUS_CONTENT",
                    Reason = $"Phát hiện nội dung có yếu tố công kích hoặc vi phạm quy tắc: '{keyword}'"
                };
            }
        }

        return new FastScanResult { IsFlagged = false };
    }

    /// <summary>
    /// Fast validator for simple images and MIME signatures.
    /// </summary>
    public static (bool IsValid, string? ErrorReason) ValidateImageBytes(byte[] bytes, string fileName)
    {
        if (bytes == null || bytes.Length == 0)
            return (false, "File ảnh rỗng.");

        if (bytes.Length > 10 * 1024 * 1024)
            return (false, "Dung lượng ảnh vượt quá 10MB cho phép.");

        // Check magic bytes for JPEG (FF D8 FF), PNG (89 50 4E 47), GIF (47 49 46 38), WEBP (52 49 46 46)
        if (bytes.Length < 4)
            return (false, "Định dạng file không hợp lệ.");

        var isJpeg = bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
        var isPng = bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;
        var isGif = bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x38;
        var isWebp = bytes.Length >= 12 && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46
                     && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50;

        if (!isJpeg && !isPng && !isGif && !isWebp)
        {
            // If SVG, check for suspicious embedded scripts
            if (fileName.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
            {
                var svgText = Encoding.UTF8.GetString(bytes);
                if (svgText.Contains("<script", StringComparison.OrdinalIgnoreCase) ||
                    svgText.Contains("javascript:", StringComparison.OrdinalIgnoreCase) ||
                    svgText.Contains("onload=", StringComparison.OrdinalIgnoreCase))
                {
                    return (false, "File SVG chứa mã script không an toàn.");
                }
                return (true, null);
            }
            return (false, "Chữ ký file ảnh không khớp với các định dạng được hỗ trợ (JPEG, PNG, GIF, WEBP).");
        }

        return (true, null);
    }

    private static string NormalizeText(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            // Replace common separators with spaces
            if (c is '.' or '_' or '-' or '*' or '@' or '!' or '#' or '$' or '%' or '^' or '&' or '(' or ')' or '/' or '\\' or '|')
            {
                sb.Append(' ');
            }
            else
            {
                sb.Append(char.ToLowerInvariant(c));
            }
        }
        return sb.ToString();
    }
}
