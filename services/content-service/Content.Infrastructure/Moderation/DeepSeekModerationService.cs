using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Content.Infrastructure.Moderation;

// Mô hình ánh xạ kết quả JSON trả về từ DeepSeek AI kiểm duyệt
public sealed class DeepSeekAiResponse
{
    [JsonPropertyName("is_violation")]
    public bool IsViolation { get; set; }

    // Mức độ vi phạm: CLEAN, SUSPICIOUS, SEVERE
    [JsonPropertyName("severity")]
    public string Severity { get; set; } = "CLEAN";

    [JsonPropertyName("confidence")]
    public double Confidence { get; set; }

    [JsonPropertyName("categories")]
    public List<string> Categories { get; set; } = new();

    [JsonPropertyName("reason_vi")]
    public string ReasonVi { get; set; } = string.Empty;

    // Hành động đề xuất: APPROVE, QUEUE_MODERATION, AUTO_REJECT
    [JsonPropertyName("action")]
    public string Action { get; set; } = "APPROVE";
}

// Giao diện dịch vụ gọi DeepSeek AI phân tích chuyên sâu nội dung nghi vấn
public interface IDeepSeekModerationService
{
    // Phân tích tiêu đề, nội dung và gợi ý từ bộ quét nhanh để trả về đánh giá kiểm duyệt
    Task<DeepSeekAiResponse> AnalyzeContentAsync(string title, string content, string? contextHint = null, CancellationToken ct = default);
}

// Dịch vụ tích hợp DeepSeek Chat API (tầng 2) để đánh giá vi phạm tiêu chuẩn cộng đồng
public sealed class DeepSeekModerationService : IDeepSeekModerationService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<DeepSeekModerationService> _logger;
    private readonly string _apiKey;
    private const string DeepSeekApiUrl = "https://api.deepseek.com/v1/chat/completions";

    public DeepSeekModerationService(HttpClient httpClient, IConfiguration configuration, ILogger<DeepSeekModerationService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _httpClient.Timeout = TimeSpan.FromSeconds(15);

        _apiKey = Environment.GetEnvironmentVariable("DEEPSEEK_API_KEY")
            ?? configuration["DEEPSEEK_API_KEY"]
            ?? configuration["DeepSeek:ApiKey"]
            ?? string.Empty;
    }

    // Gửi nội dung lên DeepSeek API dưới dạng JSON mode và phân tích kết quả trả về
    public async Task<DeepSeekAiResponse> AnalyzeContentAsync(string title, string content, string? contextHint = null, CancellationToken ct = default)
    {
        try
        {
            // Prompt hệ thống quy định các nhóm vi phạm và cấu trúc JSON bắt buộc
            var systemPrompt = @"You are a content moderation AI engine for FHub - an educational university community forum for students and staff.
Analyze the user content for violations of community guidelines.
Violation categories:
- toxic: offensive slurs, hate speech, vulgar curses
- harassment: personal attacks, defamation, doxxing, cyberbullying
- sexual: pornography, explicit sexual acts, sexually suggestive vulgarity
- violence: threats, self-harm encouragement, violence promotion
- scam: fraud, cheating on exams, buying/selling coursework/theses, spam gambling
- anti_community: extreme political agitation, sabotage

Output STRICT JSON only with keys:
{
  ""is_violation"": boolean,
  ""severity"": ""CLEAN"" | ""SUSPICIOUS"" | ""SEVERE"",
  ""confidence"": float (0.0 to 1.0),
  ""categories"": string[],
  ""reason_vi"": string (detailed explanation in polite Vietnamese),
  ""action"": ""APPROVE"" | ""QUEUE_MODERATION"" | ""AUTO_REJECT""
}

Rules for action & severity:
1. If content is clean, educational, academic debate, constructive feedback -> severity: ""CLEAN"", action: ""APPROVE"".
2. If content is borderline, ambiguous context, mild heated debate, or potential satire -> severity: ""SUSPICIOUS"", action: ""QUEUE_MODERATION"".
3. If content has severe vulgarity, pornography, clear harassment, hate speech, scam/fraud -> severity: ""SEVERE"", action: ""AUTO_REJECT"".";

            var userContent = $"[TIÊU ĐỀ]: {title}\n[NỘI DUNG]: {content}";
            if (!string.IsNullOrWhiteSpace(contextHint))
            {
                userContent += $"\n[GỢI Ý TỪ HỆ THỐNG QUÉT NHANH]: {contextHint}";
            }

            var requestPayload = new
            {
                model = "deepseek-chat",
                response_format = new { type = "json_object" },
                messages = new object[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userContent }
                },
                temperature = 0.1
            };

            // Gửi HTTP POST tới DeepSeek API kèm Bearer token
            var jsonBody = JsonSerializer.Serialize(requestPayload);
            using var request = new HttpRequestMessage(HttpMethod.Post, DeepSeekApiUrl);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
            request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning("DeepSeek API responded with HTTP {StatusCode}: {Error}", response.StatusCode, err);
                return FallbackBorderline("Không thể kết nối đến AI kiểm duyệt, tạm đưa vào hàng đợi kiểm duyệt.");
            }

            // Trích xuất nội dung JSON từ phản hồi choices[0].message.content
            var rawJson = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(rawJson);
            var root = doc.RootElement;
            var choiceContent = root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();

            if (string.IsNullOrWhiteSpace(choiceContent))
            {
                return FallbackBorderline("Nội dung AI trả về rỗng.");
            }

            var parsed = JsonSerializer.Deserialize<DeepSeekAiResponse>(choiceContent, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return parsed ?? FallbackBorderline("Không phân tích được phản hồi từ AI.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling DeepSeek API for moderation scan.");
            return FallbackBorderline("Lỗi hệ thống khi phân tích AI, chuyển BQT xét duyệt thủ công.");
        }
    }

    // Phương án dự phòng khi AI lỗi/không phản hồi: đưa về trạng thái SUSPICIOUS để BQT duyệt thủ công
    private static DeepSeekAiResponse FallbackBorderline(string note) => new()
    {
        IsViolation = true,
        Severity = "SUSPICIOUS",
        Confidence = 0.5,
        Categories = new List<string> { "system_fallback" },
        ReasonVi = note,
        Action = "QUEUE_MODERATION"
    };
}
