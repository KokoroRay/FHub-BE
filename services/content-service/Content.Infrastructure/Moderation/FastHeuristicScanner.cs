using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using StbImageSharp;

namespace Content.Infrastructure.Moderation;

// Kết quả quét nhanh tầng 1 (heuristic) cho văn bản
public sealed class FastScanResult
{
    public bool IsFlagged { get; init; }
    public bool IsSevere { get; init; }
    public string? MatchedPattern { get; init; }
    public string Category { get; init; } = "CLEAN";
    public string Reason { get; init; } = string.Empty;
}

// Bộ quét heuristic nhanh phía server cho văn bản, tên tệp và hình ảnh (NSFW / magic bytes)
public static class FastHeuristicScanner
{
    // Danh sách từ khóa vi phạm nghiêm trọng: 18+, thô tục nặng, cực đoan, ma túy, cờ bạc
    private static readonly string[] SevereKeywords =
    {
        // Ngôn từ chửi thề và xúc phạm thô tục
        "đụ má", "đụ mẹ", "địt mẹ", "địt cụ", "địt", "cặc", "lồn", "buồi", "thủ dâm",
        "hiếp dâm", "ấu dâm", "phản động", "chống phá", "mua ma túy", "bán cần sa",
        "thuốc lắc", "cờ bạc online", "đá gà trực tuyến", "đánh sập", "khủng bố",
        "vãi lồn", "vcl", "như cái lồn", "như cái lon", "như lồn", "như lon", "như cặc", "như buồi",
        "đồ chó", "thằng chó", "con đĩ", "đồ ngu", "óc chó", "dcm", "dkm", "đm",

        // Nội dung 18+, khỏa thân, khiêu dâm và môi giới nhạy cảm
        "ảnh nóng", "clip nóng", "clip sex", "phim sex", "phim heo", "lộ clip", "link sex",
        "show hàng", "lộ hàng", "khoe hàng", "khoe thân", "khoe vú", "khoe bướm", "khoe cu",
        "chat sex", "gái gọi", "bán dâm", "khiêu dâm", "18+", "18 cộng", "khỏa thân",
        "nude", "porn", "không che"
    };

    // Danh sách từ khóa nghi vấn: quấy rối, gian lận học thuật, lừa đảo, spam
    private static readonly string[] SuspiciousKeywords =
    {
        "mẹ mày", "chết đi", "lừa đảo", "scam", "bùng kèo", "vay tiền nóng",
        "bán acc", "mua đồ án", "làm thuê đồ án", "hack điểm", "gian lận thi",
        "bao điểm", "chạy điểm", "dốt nát", "cút đi"
    };

    // Regex phát hiện teencode và biến thể lách luật của từ tục
    // Bắt buộc có ký tự ngăn cách (+) cho các từ dễ trùng tiếng Việt chuẩn như "các", "cạc", "lớn", "lợn", "buổi" để tránh báo nhầm
    private static readonly Regex TeencodeRegex = new(
        @"(?i)\b([dđ][._\s-]*m|[dđ][._\s-]*k[._\s-]*m|v[._\s-]*c[._\s-]*l|c[._\s-]+[aăặ][._\s-]+[ck]|cặk|kak|l[._\s-]+[oòóỏõọôồốổỗộ][._\s-]+n|lồz|loz|[dđ][._\s-]+[iìíỉĩị][._\s-]+t|[dđ]jt|b[._\s-]+[uùúủũụ][._\s-]+[oôòóỏõọôồốỗộ][._\s-]+i)\b",
        RegexOptions.Compiled);

    // Regex phát hiện các cụm từ vi phạm nghiêm trọng (tục tĩu hoặc từ ghép 18+)
    private static readonly Regex SeverePhraseRegex = new(
        @"(?i)(\bnhư\s+(cái\s+)?(lon|lồn|cặc|buồi)\b|\b(ảnh|clip|video|link)\s*(nóng|sex|heo|18\+|lộ)\b)",
        RegexOptions.Compiled);

    private static readonly Regex UrlExtractRegex = new(
        @"https?://[^\s<>""'\)\]\}`]+",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex MaliciousBacklinkUrlRegex = new(
        @"(?i)https?://[^\s<>""'\)\]\}`]*?(nhacai|cacuoc|cado|tai-?xiu|xoc-?dia|no-?hu|da-?ga|casino|bet88|kubet|fun88|w88|fb88|m88|188bet|vn88|bk8|jun88|hi88|new88|789bet|f8bet|shbet|go88|sunwin|rikvip|phimlau|phimmoi|motphim|motchill|rophim|subnhanh|kkphim|ophim|dongphym|phim1080|xemphim)[^\s<>""'\)\]\}`]*",
        RegexOptions.Compiled);

    public static List<string> ExtractExternalUrls(string? title, string? content)
    {
        var combined = $"{title ?? ""} {content ?? ""}";
        var urls = new List<string>();
        if (string.IsNullOrWhiteSpace(combined)) return urls;

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match match in UrlExtractRegex.Matches(combined))
        {
            var url = match.Value.TrimEnd('.', ',', ';', ':', '!', '?', '\'', '"', ')', ']', '}', '>');
            if (string.IsNullOrWhiteSpace(url)) continue;
            if (url.Contains("fhub.com.vn", StringComparison.OrdinalIgnoreCase) ||
                url.Contains("/api/content/media/", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (seen.Add(url))
            {
                urls.Add(url);
            }
        }
        return urls;
    }

    // Danh sách từ khóa nhạy cảm 18+ dùng để kiểm tra tên tệp tải lên
    private static readonly string[] SensitiveFileNameKeywords =
    {
        "nude", "sex", "porn", "anh-nong", "anh_nong", "clip-nong", "clip_nong",
        "18plus", "18+", "xxx", "gai-goi", "khoe-hang", "show-hang", "hentai",
        "lo-clip", "fuck", "dick", "pussy", "tit", "boobs"
    };

    // Quét nhanh tiêu đề và nội dung văn bản qua 4 bước: từ khóa nặng -> cụm từ -> teencode -> từ khóa nghi vấn
    public static FastScanResult ScanText(string? title, string? content)
    {
        var combined = $"{title ?? ""} {content ?? ""}".Trim();
        if (string.IsNullOrWhiteSpace(combined))
        {
            return new FastScanResult { IsFlagged = false };
        }

        var normalized = NormalizeText(combined);

        // 1. Kiểm tra danh sách từ khóa vi phạm nghiêm trọng
        foreach (var keyword in SevereKeywords)
        {
            if (normalized.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                var isAdult = keyword is "ảnh nóng" or "clip nóng" or "clip sex" or "phim sex" or "phim heo"
                    or "lộ clip" or "link sex" or "show hàng" or "lộ hàng" or "khoe hàng" or "khoe thân"
                    or "khoe vú" or "khoe bướm" or "khoe cu" or "chat sex" or "gái gọi" or "bán dâm"
                    or "khiêu dâm" or "18+" or "18 cộng" or "khỏa thân" or "nude" or "porn" or "không che";

                return new FastScanResult
                {
                    IsFlagged = true,
                    IsSevere = true,
                    MatchedPattern = keyword,
                    Category = isAdult ? "SEXUAL_CONTENT" : "SEVERE_VULGARITY",
                    Reason = isAdult
                        ? $"Văn bản bài viết chứa từ khóa nhạy cảm / 18+: '{keyword}'."
                        : $"Văn bản bài viết chứa ngôn từ không phù hợp hoặc thô tục: '{keyword}'."
                };
            }
        }

        // 2. Kiểm tra regex cụm từ vi phạm nghiêm trọng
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

        // 2b. Kiểm tra nhanh các URL backlink độc hại đã biết (cờ bạc / phim lậu)
        var maliciousUrlMatch = MaliciousBacklinkUrlRegex.Match(combined);
        if (maliciousUrlMatch.Success)
        {
            return new FastScanResult
            {
                IsFlagged = true,
                IsSevere = true,
                MatchedPattern = maliciousUrlMatch.Value,
                Category = "MALICIOUS_BACKLINK",
                Reason = "Phát hiện liên kết độc hại (cờ bạc / phim lậu)"
            };
        }

        // 3. Kiểm tra regex teencode / biến thể lách luật
        var match = TeencodeRegex.Match(combined);
        if (match.Success)
        {
            return new FastScanResult
            {
                IsFlagged = true,
                IsSevere = true, // Các biến thể teencode thô tục như d.m, l.o.n, c.a.c được tính là vi phạm nghiêm trọng
                MatchedPattern = match.Value,
                Category = "SEVERE_VULGARITY",
                Reason = $"Phát hiện từ ngữ viết tắt hoặc biến thể xúc phạm: '{match.Value}'"
            };
        }

        // 4. Kiểm tra danh sách từ khóa nghi vấn cần chuyển AI / kiểm duyệt viên đánh giá thêm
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
                    Reason = "Nội dung có dấu hiệu vi phạm quy tắc thảo luận cộng đồng."
                };
            }
        }

        return new FastScanResult { IsFlagged = false };
    }

    // Kiểm tra tên tệp có chứa từ khóa 18+ hoặc nhạy cảm hay không
    public static (bool IsFlagged, string? Reason) ScanFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return (false, null);

        var lower = fileName.ToLowerInvariant();
        foreach (var kw in SensitiveFileNameKeywords)
        {
            if (lower.Contains(kw, StringComparison.OrdinalIgnoreCase))
            {
                return (true, "Tên tệp hình ảnh vi phạm Tiêu chuẩn cộng đồng (chứa từ khóa nhạy cảm).");
            }
        }

        return (false, null);
    }

    // Phân tích nhanh luồng ảnh theo mô hình màu da YCbCr (lấy mẫu ~4096 điểm ảnh) để phát hiện ảnh NSFW/khỏa thân
    public static (bool IsNsfw, double SkinRatio, string? Reason) DetectNsfwSkinTone(Stream stream)
    {
        MemoryStream? tempMs = null;
        try
        {
            Stream effectiveStream = stream;
            if (!stream.CanSeek)
            {
                tempMs = new MemoryStream();
                stream.CopyTo(tempMs);
                tempMs.Position = 0;
                effectiveStream = tempMs;
            }
            else
            {
                stream.Position = 0;
            }

            var image = ImageResult.FromStream(effectiveStream, ColorComponents.RedGreenBlue);
            if (image == null || image.Width <= 0 || image.Height <= 0 || image.Data == null || image.Data.Length == 0)
            {
                return (false, 0, null);
            }

            int totalPixels = image.Width * image.Height;
            int step = Math.Max(1, totalPixels / 4096);
            int sampledPixels = 0;
            int skinPixelCount = 0;

            for (int p = 0; p < totalPixels; p += step)
            {
                int index = p * 3;
                if (index + 2 >= image.Data.Length) break;

                int r = image.Data[index];
                int g = image.Data[index + 1];
                int b = image.Data[index + 2];

                // Chuyển đổi sang không gian màu YCbCr để nhận diện tông màu da (có biên độ cho da sáng/châu Á)
                double cb = -0.168736 * r - 0.331264 * g + 0.5 * b + 128;
                double cr = 0.5 * r - 0.418688 * g - 0.081312 * b + 128;

                // Loại trừ nền pastel ấm sáng thường gặp ở slide, ảnh minh họa hoặc infographic
                double y = 0.299 * r + 0.587 * g + 0.114 * b;
                bool isPastelBg = (r > 215 && g > 195 && b > 155 && y > 205);
                if (isPastelBg)
                {
                    sampledPixels++;
                    continue;
                }

                // Kiểm tra ngưỡng màu da thật: kênh đỏ trội hơn rõ rệt so với xanh lá (r - g >= 12) và xanh dương (r - b >= 15)
                bool isSkin = (r > 80 && g > 30 && b > 15 &&
                               (r - g) >= 12 && r > b && (r - b) >= 15 &&
                               (cb >= 77 && cb <= 133) &&
                               (cr >= 130 && cr <= 175) &&
                               (Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b)) >= 12) &&
                               !(r > 248 && g > 248 && b > 248));

                if (isSkin)
                {
                    skinPixelCount++;
                }

                sampledPixels++;
            }

            if (stream.CanSeek)
            {
                stream.Position = 0;
            }

            if (sampledPixels == 0) return (false, 0, null);

            double skinRatio = (double)skinPixelCount / sampledPixels;

            if (skinRatio >= 0.70)
            {
                return (true, skinRatio, "Hình ảnh vi phạm nghiêm trọng Tiêu chuẩn cộng đồng (chứa nội dung mang tính chất 18+, khiêu dâm hoặc khỏa thân). Tệp bị hệ thống từ chối tải lên.");
            }

            if (skinRatio >= 0.20)
            {
                return (true, skinRatio, "Hình ảnh chứa nội dung nhạy cảm hoặc hở hang, không phù hợp với Tiêu chuẩn cộng đồng. Bài viết được tạm giữ 3 ngày và ẩn khỏi toàn bộ trang web để bạn có thể gửi giải trình kháng cáo.");
            }

            return (false, skinRatio, null);
        }
        catch
        {
            if (stream.CanSeek)
            {
                stream.Position = 0;
            }
            return (false, 0, null);
        }
        finally
        {
            tempMs?.Dispose();
        }
    }

    // Kiểm tra dung lượng, mã độc SVG và chữ ký nhị phân (magic bytes) của tệp hình ảnh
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

    // Chuẩn hóa văn bản về chữ thường và thay các ký tự phân tách đặc biệt bằng khoảng trắng
    private static string NormalizeText(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            // Thay thế các ký tự phân cách phổ biến bằng khoảng trắng để dễ khớp từ khóa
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
