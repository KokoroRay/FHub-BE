using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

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
    // Severe keywords: 18+ porn, explicit slurs, vulgar insults, extremism, drugs
    private static readonly string[] SevereKeywords =
    {
        // Profanities & vulgar insults
        "đụ má", "đụ mẹ", "địt mẹ", "địt cụ", "địt", "cặc", "lồn", "buồi", "thủ dâm",
        "hiếp dâm", "ấu dâm", "phản động", "chống phá", "mua ma túy", "bán cần sa",
        "thuốc lắc", "cờ bạc online", "đá gà trực tuyến", "đánh sập", "khủng bố",
        "vãi lồn", "vcl", "như cái lồn", "như cái lon", "như lồn", "như lon", "như cặc", "như buồi",
        "đồ chó", "thằng chó", "con đĩ", "đồ ngu", "óc chó", "dcm", "dkm", "đm",

        // 18+ Adult, Nudity, Pornography & Escorts
        "ảnh nóng", "clip nóng", "clip sex", "phim sex", "phim heo", "lộ clip", "link sex",
        "show hàng", "lộ hàng", "khoe hàng", "khoe thân", "khoe vú", "khoe bướm", "khoe cu",
        "chat sex", "gái gọi", "bán dâm", "khiêu dâm", "18+", "18 cộng", "khỏa thân",
        "nude", "porn", "không che", "inbox xem ảnh", "inbox xem clip", "xem thêm inbox",
        "muốn xem thêm inbox", "inbox mình", "inbox em", "inbox tao"
    };

    // Suspicious keywords: harassment, cheating, academic fraud, spam
    private static readonly string[] SuspiciousKeywords =
    {
        "mẹ mày", "chết đi", "lừa đảo", "scam", "bùng kèo", "vay tiền nóng",
        "bán acc", "mua đồ án", "làm thuê đồ án", "hack điểm", "gian lận thi",
        "bao điểm", "chạy điểm", "dốt nát", "cút đi"
    };

    // Regex to match teencode & variations
    private static readonly Regex TeencodeRegex = new(
        @"(?i)\b(d[._\s-]*m|d[._\s-]*k[._\s-]*m|c[._\s-]*[aàáảãạâầấẩẫậăằắẳẵặ][._\s-]*c|l[._\s-]*[oòóỏõọôồốổỗộơờớởỡợ][._\s-]*n|v[._\s-]*c[._\s-]*l|d[._\s-]*[iìíỉĩị][._\s-]*t|b[._\s-]*[uùúủũụ][._\s-]*[oôòóỏõọôồốổỗộ][._\s-]*i)\b",
        RegexOptions.Compiled);

    private static readonly Regex SeverePhraseRegex = new(
        @"(?i)(\bnhư\s+(cái\s+)?(lon|lồn|cặc|buồi)\b|\b(ảnh|clip|video|link)\s*(nóng|sex|heo|18\+|lộ)\b|\binbox\s*(mình|tao|em)?\s*(để\s*)?(xem|lấy))",
        RegexOptions.Compiled);

    // Filename 18+ sensitive keywords
    private static readonly string[] SensitiveFileNameKeywords =
    {
        "nude", "sex", "porn", "anh-nong", "anh_nong", "clip-nong", "clip_nong",
        "18plus", "18+", "xxx", "gai-goi", "khoe-hang", "show-hang", "hentai",
        "lo-clip", "fuck", "dick", "pussy", "tit", "boobs"
    };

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
                    Reason = $"Phát hiện từ khóa vi phạm tiêu chuẩn nghiêm trọng (18+ / thô tục): '{keyword}'"
                };
            }
        }

        // 2. Check Severe Phrase Regex
        var severePhraseMatch = SeverePhraseRegex.Match(combined);
        if (severePhraseMatch.Success)
        {
            return new FastScanResult
            {
                IsFlagged = true,
                IsSevere = true,
                MatchedPattern = severePhraseMatch.Value,
                Category = "SEVERE_VULGARITY",
                Reason = $"Phát hiện cụm từ vi phạm tiêu chuẩn cộng đồng: '{severePhraseMatch.Value}'"
            };
        }

        // 3. Check Teencode Regex
        var match = TeencodeRegex.Match(combined);
        if (match.Success)
        {
            return new FastScanResult
            {
                IsFlagged = true,
                IsSevere = true, // Teencode profanities like d.m, l.o.n, c.a.c are severe violations
                MatchedPattern = match.Value,
                Category = "SEVERE_VULGARITY",
                Reason = $"Phát hiện từ ngữ viết tắt hoặc biến thể xúc phạm: '{match.Value}'"
            };
        }

        // 4. Check Suspicious Keywords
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
    /// Checks if a file name carries explicit, 18+ or sexual terms.
    /// </summary>
    public static (bool IsFlagged, string? Reason) ScanFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return (false, null);

        var lower = fileName.ToLowerInvariant();
        foreach (var kw in SensitiveFileNameKeywords)
        {
            if (lower.Contains(kw, StringComparison.OrdinalIgnoreCase))
            {
                return (true, $"Tên tệp ảnh '{fileName}' chứa từ khóa nhạy cảm ({kw}) vi phạm Tiêu chuẩn cộng đồng.");
            }
        }

        return (false, null);
    }

    /// <summary>
    /// Analyzes an image stream for explicit NSFW / nudity content using YCbCr skin tone heuristic.
    /// Fast execution (< 5ms) on downscaled 64x64 bitmap.
    /// </summary>
    public static (bool IsNsfw, double SkinRatio, string? Reason) DetectNsfwSkinTone(Stream stream)
    {
        try
        {
            if (stream.CanSeek)
            {
                stream.Position = 0;
            }

            using var image = Image.Load<Rgba32>(stream);
            image.Mutate(x => x.Resize(new ResizeOptions
            {
                Size = new Size(64, 64),
                Mode = ResizeMode.Stretch
            }));

            int skinPixelCount = 0;
            int totalPixels = image.Width * image.Height;

            image.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < accessor.Height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = 0; x < accessor.Width; x++)
                    {
                        var pixel = row[x];
                        int r = pixel.R;
                        int g = pixel.G;
                        int b = pixel.B;

                        // YCbCr skin tone detection model:
                        double cb = -0.168736 * r - 0.331264 * g + 0.5 * b + 128;
                        double cr = 0.5 * r - 0.418688 * g - 0.081312 * b + 128;

                        if (cb >= 77 && cb <= 127 && cr >= 133 && cr <= 173 && r > g && r > b && (r - g) >= 15)
                        {
                            skinPixelCount++;
                        }
                    }
                }
            });

            double skinRatio = (double)skinPixelCount / totalPixels;

            // Reset stream position for downstream saving
            if (stream.CanSeek)
            {
                stream.Position = 0;
            }

            if (skinRatio > 0.35)
            {
                return (true, skinRatio, $"Hình ảnh có tỷ lệ vùng da hở cao ({skinRatio:P1}), nghi vấn vi phạm tiêu chuẩn cộng đồng (18+ / nội dung nhạy cảm).");
            }

            return (false, skinRatio, null);
        }
        catch
        {
            // Reset stream if seekable
            if (stream.CanSeek)
            {
                stream.Position = 0;
            }
            return (false, 0, null);
        }
    }

    /// <summary>
    /// Fast validator for simple images and MIME signatures.
    /// </summary>
    public static (bool IsValid, string? ErrorReason) ValidateImageBytes(byte[] bytes, string fileName)
    {
        if (bytes == null || bytes.Length == 0)
            return (false, "File ảnh rỗng.");

        if (bytes.Length > 15 * 1024 * 1024)
            return (false, "Dung lượng ảnh vượt quá 15MB cho phép.");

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

        if (bytes.Length > 512)
        {
            var isJpeg = bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
            var isPng = bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;
            var isGif = bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x38;
            var isWebp = bytes.Length >= 12 && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46
                         && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50;

            if (!isJpeg && !isPng && !isGif && !isWebp)
            {
                return (false, "Chữ ký file ảnh không khớp với các định dạng được hỗ trợ (JPEG, PNG, GIF, WEBP).");
            }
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
