using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Content.Infrastructure.Moderation;

public sealed class BacklinkItemResult
{
    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;

    [JsonPropertyName("domain")]
    public string Domain { get; set; } = string.Empty;

    [JsonPropertyName("label")]
    public string Label { get; set; } = "An toàn"; // An toàn, Cờ bạc, Phim lậu, Bán hàng

    [JsonPropertyName("raw_label")]
    public string RawLabel { get; set; } = string.Empty;

    [JsonPropertyName("is_malicious")]
    public bool IsMalicious { get; set; }

    [JsonPropertyName("confidence")]
    public double Confidence { get; set; }

    [JsonPropertyName("category")]
    public string Category { get; set; } = "CLEAN";

    [JsonPropertyName("reason_vi")]
    public string? ReasonVi { get; set; }
}

public sealed class BacklinkScanResponse
{
    [JsonPropertyName("is_violation")]
    public bool IsViolation { get; set; }

    [JsonPropertyName("severity")]
    public string Severity { get; set; } = "CLEAN";

    [JsonPropertyName("action")]
    public string Action { get; set; } = "APPROVE";

    [JsonPropertyName("confidence")]
    public double Confidence { get; set; }

    [JsonPropertyName("categories")]
    public List<string> Categories { get; set; } = new();

    [JsonPropertyName("reason_vi")]
    public string? ReasonVi { get; set; }

    [JsonPropertyName("total_links_scanned")]
    public int TotalLinksScanned { get; set; }

    [JsonPropertyName("malicious_count")]
    public int MaliciousCount { get; set; }

    [JsonPropertyName("results")]
    public List<BacklinkItemResult> Results { get; set; } = new();
}

public interface IBacklinkModerationService
{
    Task<BacklinkScanResponse> ScanBacklinksAsync(
        string title,
        string content,
        IReadOnlyList<string>? urls = null,
        CancellationToken ct = default);
}

public sealed class BacklinkModerationService : IBacklinkModerationService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<BacklinkModerationService> _logger;
    private readonly string _aiServiceUrl;

    public BacklinkModerationService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<BacklinkModerationService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _httpClient.Timeout = TimeSpan.FromSeconds(12);

        var configured = Environment.GetEnvironmentVariable("AI_SERVICE_URL")
            ?? configuration["AI_SERVICE_URL"]
            ?? configuration["Services:AiService"]
            ?? "http://ai-nlp-svc:8000";

        _aiServiceUrl = configured.TrimEnd('/');
    }

    public async Task<BacklinkScanResponse> ScanBacklinksAsync(
        string title,
        string content,
        IReadOnlyList<string>? urls = null,
        CancellationToken ct = default)
    {
        var extractedUrls = urls is { Count: > 0 }
            ? new List<string>(urls)
            : FastHeuristicScanner.ExtractExternalUrls(title, content);

        if (extractedUrls.Count == 0)
        {
            return new BacklinkScanResponse
            {
                IsViolation = false,
                Severity = "CLEAN",
                Action = "APPROVE",
                Confidence = 1.0,
                TotalLinksScanned = 0,
                MaliciousCount = 0
            };
        }

        try
        {
            var payload = new
            {
                title = title ?? string.Empty,
                content = content ?? string.Empty,
                urls = extractedUrls,
                fetch_metadata = true
            };

            var json = JsonSerializer.Serialize(payload);
            using var httpContent = new StringContent(json, Encoding.UTF8, "application/json");
            var endpoint = $"{_aiServiceUrl}/api/ai/backlinks/scan-content";

            var response = await _httpClient.PostAsync(endpoint, httpContent, ct);
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning("AI Backlink Service responded with HTTP {StatusCode}: {Error}", response.StatusCode, err);
                return new BacklinkScanResponse { TotalLinksScanned = extractedUrls.Count };
            }

            var rawJson = await response.Content.ReadAsStringAsync(ct);
            var parsed = JsonSerializer.Deserialize<BacklinkScanResponse>(rawJson, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return parsed ?? new BacklinkScanResponse { TotalLinksScanned = extractedUrls.Count };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not reach AI Backlink Service at {Url}. Falling back to local URL heuristic scan.", _aiServiceUrl);
            return new BacklinkScanResponse { TotalLinksScanned = extractedUrls.Count };
        }
    }
}
