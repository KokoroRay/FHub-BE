using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Content.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Content.Infrastructure.Moderation;

// Kết quả phân tích văn bản từ OpenAI Moderation API (omni-moderation-latest)
public sealed class OpenAiTextModerationResponse
{
    public bool IsViolation { get; set; }
    public string Severity { get; set; } = "CLEAN";
    public double Confidence { get; set; }
    public List<string> Categories { get; set; } = new();
    public string ReasonVi { get; set; } = string.Empty;
    public string Action { get; set; } = "APPROVE";
}

// Giao diện dịch vụ kiểm duyệt văn bản chuyên sâu bằng OpenAI Moderation API
public interface ITextModerationService
{
    Task<OpenAiTextModerationResponse> AnalyzeContentAsync(
        string title,
        string content,
        string? contextHint = null,
        CancellationToken ct = default);
}

// Dịch vụ kiểm duyệt nội dung đa phương thức (văn bản + hình ảnh) sử dụng OpenAI omni-moderation-latest
public sealed class OpenAiModerationService(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<OpenAiModerationService> logger) : IImageModerationService, ITextModerationService
{
    private const string OpenAiModerationEndpoint = "https://api.openai.com/v1/moderations";
    private const string ModerationModel = "omni-moderation-latest";

    private static readonly Dictionary<string, string> CategoryMessages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["sexual"] = "nội dung 18+, khiêu dâm hoặc khỏa thân",
        ["sexual/minors"] = "nội dung nhạy cảm liên quan đến trẻ vị thành niên",
        ["violence"] = "nội dung bạo lực hoặc đe dọa",
        ["violence/graphic"] = "hình ảnh bạo lực máu me, ghê rợn",
        ["self-harm"] = "nội dung tự gây thương tích hoặc tự tử",
        ["self-harm/intent"] = "nội dung khuyến khích tự gây thương tích",
        ["self-harm/instructions"] = "hướng dẫn tự gây thương tích",
        ["hate"] = "nội dung thù ghét, phân biệt đối xử",
        ["hate/threatening"] = "nội dung thù ghét kèm đe dọa",
        ["harassment"] = "nội dung quấy rối, xúc phạm",
        ["harassment/threatening"] = "nội dung quấy rối kèm đe dọa",
        ["illicit"] = "nội dung bất hợp pháp",
        ["illicit/violent"] = "nội dung bất hợp pháp có tính chất bạo lực",
    };

    public async Task<OpenAiTextModerationResponse> AnalyzeContentAsync(
        string title,
        string content,
        string? contextHint = null,
        CancellationToken ct = default)
    {
        var apiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            logger.LogWarning("OPENAI_API_KEY is not configured. Routing flagged text to moderation queue.");
            return FallbackBorderline("Chưa cấu hình OPENAI_API_KEY; chuyển nội dung nghi vấn vào hàng đợi kiểm duyệt.");
        }

        var combinedText = string.IsNullOrWhiteSpace(title)
            ? content
            : $"{title}\n\n{content}";

        if (combinedText.Length > 8000)
        {
            combinedText = combinedText[..8000];
        }

        try
        {
            var payload = new
            {
                model = ModerationModel,
                input = combinedText
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, OpenAiModerationEndpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey.Trim());
            request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));

            using var response = await httpClient.SendAsync(request, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("OpenAI text moderation API returned HTTP {StatusCode}.", (int)response.StatusCode);
                return FallbackBorderline($"OpenAI Moderation API trả về mã lỗi HTTP {(int)response.StatusCode}.");
            }

            var json = await response.Content.ReadAsStringAsync(timeoutCts.Token);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("results", out var results) || results.GetArrayLength() == 0)
            {
                return new OpenAiTextModerationResponse
                {
                    IsViolation = false,
                    Severity = "CLEAN",
                    Confidence = 0.9,
                    Action = "APPROVE"
                };
            }

            var first = results[0];
            var flagged = first.TryGetProperty("flagged", out var flaggedProp) && flaggedProp.GetBoolean();

            var matchedCategories = new List<string>();
            var descriptions = new List<string>();
            if (first.TryGetProperty("categories", out var categories) && categories.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in categories.EnumerateObject())
                {
                    if (prop.Value.ValueKind == JsonValueKind.True)
                    {
                        matchedCategories.Add(prop.Name);
                        if (CategoryMessages.TryGetValue(prop.Name, out var desc))
                        {
                            descriptions.Add(desc);
                        }
                    }
                }
            }

            double maxScore = 0.0;
            if (first.TryGetProperty("category_scores", out var scores) && scores.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in scores.EnumerateObject())
                {
                    if (prop.Value.ValueKind == JsonValueKind.Number && prop.Value.TryGetDouble(out var score) && score > maxScore)
                    {
                        maxScore = score;
                    }
                }
            }

            if (!flagged && matchedCategories.Count == 0)
            {
                return new OpenAiTextModerationResponse
                {
                    IsViolation = false,
                    Severity = "CLEAN",
                    Confidence = Math.Round(1.0 - maxScore, 2),
                    Action = "APPROVE"
                };
            }

            var isSevere = maxScore >= 0.65 || matchedCategories.Any(c =>
                c.StartsWith("sexual", StringComparison.OrdinalIgnoreCase) ||
                c.StartsWith("violence", StringComparison.OrdinalIgnoreCase) ||
                c.StartsWith("self-harm", StringComparison.OrdinalIgnoreCase) ||
                c.StartsWith("hate", StringComparison.OrdinalIgnoreCase) ||
                c.StartsWith("harassment", StringComparison.OrdinalIgnoreCase));

            var reasonDetail = descriptions.Count > 0
                ? string.Join(", ", descriptions)
                : string.Join(", ", matchedCategories);

            return new OpenAiTextModerationResponse
            {
                IsViolation = true,
                Severity = isSevere ? "SEVERE" : "SUSPICIOUS",
                Confidence = maxScore > 0 ? Math.Round(maxScore, 2) : 0.85,
                Categories = matchedCategories,
                ReasonVi = $"Nội dung vi phạm Tiêu chuẩn cộng đồng (OpenAI phát hiện: {reasonDetail}).",
                Action = isSevere ? "AUTO_REJECT" : "QUEUE_MODERATION"
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "OpenAI text moderation API call failed. Routing to moderation queue.");
            return FallbackBorderline("Không thể kết nối OpenAI Moderation API; chuyển vào hàng đợi kiểm duyệt.");
        }
    }

    public async Task<ImageModerationResult> ModerateImageAsync(
        byte[] imageBytes,
        string? contentType,
        string fileName,
        CancellationToken ct = default)
    {
        if (imageBytes is null || imageBytes.Length == 0)
        {
            return new ImageModerationResult(false, null, null, "Skipped:Empty");
        }

        // SVG là ảnh vector XML (không phải raster cho Vision API), kiểm tra nhanh script XSS
        var ext = Path.GetExtension(fileName);
        if (string.Equals(ext, ".svg", StringComparison.OrdinalIgnoreCase))
        {
            var svgText = Encoding.UTF8.GetString(imageBytes);
            if (svgText.Contains("<script", StringComparison.OrdinalIgnoreCase)
                || svgText.Contains("onerror=", StringComparison.OrdinalIgnoreCase)
                || svgText.Contains("onload=", StringComparison.OrdinalIgnoreCase))
            {
                return new ImageModerationResult(
                    true,
                    "xss/svg",
                    "Tệp SVG chứa mã kịch bản không an toàn và bị từ chối tải lên.",
                    "SvgSecurityCheck");
            }
            return new ImageModerationResult(false, null, null, "SvgSecurityCheck");
        }

        var apiKey = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            logger.LogWarning("OPENAI_API_KEY is not configured. Falling back to local heuristic image moderation.");
            return RunHeuristicFallback(imageBytes);
        }

        try
        {
            var mime = ResolveMimeType(contentType, ext);
            var dataUrl = $"data:{mime};base64,{Convert.ToBase64String(imageBytes)}";

            var payload = new
            {
                model = ModerationModel,
                input = new object[]
                {
                    new
                    {
                        type = "image_url",
                        image_url = new { url = dataUrl }
                    }
                }
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, OpenAiModerationEndpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey.Trim());
            request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));

            using var response = await httpClient.SendAsync(request, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "OpenAI moderation API returned HTTP {StatusCode} for {FileName}. Falling back to local heuristic.",
                    (int)response.StatusCode,
                    fileName);
                return RunHeuristicFallback(imageBytes);
            }

            var json = await response.Content.ReadAsStringAsync(timeoutCts.Token);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("results", out var results) || results.GetArrayLength() == 0)
            {
                return new ImageModerationResult(false, null, null, $"OpenAI:{ModerationModel}");
            }

            var first = results[0];
            var flagged = first.TryGetProperty("flagged", out var flaggedProp) && flaggedProp.GetBoolean();
            if (!flagged)
            {
                logger.LogInformation("Image '{FileName}' passed OpenAI {Model} moderation.", fileName, ModerationModel);
                return new ImageModerationResult(false, null, null, $"OpenAI:{ModerationModel}");
            }

            string? matchedCategory = null;
            var descriptions = new List<string>();
            if (first.TryGetProperty("categories", out var categories) && categories.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in categories.EnumerateObject())
                {
                    if (prop.Value.ValueKind == JsonValueKind.True)
                    {
                        matchedCategory ??= prop.Name;
                        if (CategoryMessages.TryGetValue(prop.Name, out var desc))
                        {
                            descriptions.Add(desc);
                        }
                    }
                }
            }

            var reasonDetail = descriptions.Count > 0
                ? string.Join(", ", descriptions)
                : (matchedCategory ?? "nội dung không phù hợp");

            logger.LogWarning(
                "Image '{FileName}' flagged by OpenAI {Model} (category={Category}).",
                fileName,
                ModerationModel,
                matchedCategory ?? "unknown");

            return new ImageModerationResult(
                true,
                matchedCategory ?? "policy_violation",
                $"Hình ảnh vi phạm Tiêu chuẩn cộng đồng (AI phát hiện: {reasonDetail}). Tệp bị hệ thống từ chối tải lên.",
                $"OpenAI:{ModerationModel}");
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "OpenAI moderation API call failed for '{FileName}'. Falling back to local heuristic.", fileName);
            return RunHeuristicFallback(imageBytes);
        }
    }

    private string? ResolveApiKey() =>
        configuration["OPENAI_API_KEY"]
        ?? configuration["OpenAI:ApiKey"]
        ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY");

    private static OpenAiTextModerationResponse FallbackBorderline(string note) => new()
    {
        IsViolation = true,
        Severity = "SUSPICIOUS",
        Confidence = 0.6,
        Categories = new List<string> { "review_required" },
        ReasonVi = note,
        Action = "QUEUE_MODERATION"
    };

    private static ImageModerationResult RunHeuristicFallback(byte[] imageBytes)
    {
        using var ms = new MemoryStream(imageBytes);
        var (isNsfw, skinRatio, nsfwReason) = FastHeuristicScanner.DetectNsfwSkinTone(ms);
        if (isNsfw && skinRatio >= 0.60)
        {
            return new ImageModerationResult(
                true,
                "sexual",
                nsfwReason ?? "Hình ảnh vi phạm nghiêm trọng Tiêu chuẩn cộng đồng (chứa nội dung mang tính chất 18+, khiêu dâm hoặc khỏa thân). Tệp bị hệ thống từ chối tải lên.",
                "HeuristicFallback");
        }
        return new ImageModerationResult(false, null, null, "HeuristicFallback");
    }

    private static string ResolveMimeType(string? contentType, string? ext)
    {
        if (!string.IsNullOrWhiteSpace(contentType) && contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            return contentType.Split(';')[0].Trim().ToLowerInvariant();
        }
        return (ext ?? "").ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            _ => "image/jpeg"
        };
    }
}
