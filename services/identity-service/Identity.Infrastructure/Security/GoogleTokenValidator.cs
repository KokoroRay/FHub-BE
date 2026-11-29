using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Identity.Application.Interfaces;
using Identity.Domain.Exceptions;

namespace Identity.Infrastructure.Security;

// Dịch vụ xác thực Google ID Token cho luồng đăng nhập Google SSO
public sealed class GoogleTokenValidator : IGoogleTokenValidator
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GoogleTokenValidator> _logger;

    public GoogleTokenValidator(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<GoogleTokenValidator> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    // Xác thực Google ID Token (hỗ trợ mock token ở môi trường Dev/Test và gọi Google tokeninfo ở Production)
    public async Task<GoogleUserInfo> ValidateAsync(string idToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idToken))
        {
            throw new IdentityValidationException("IdToken", "Google ID token cannot be empty.");
        }

        var token = idToken.Trim();
        var env = _configuration["ASPNETCORE_ENVIRONMENT"]
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? "Development";

        var isDevOrTest = env.Equals("Development", StringComparison.OrdinalIgnoreCase)
            || env.Equals("Testing", StringComparison.OrdinalIgnoreCase)
            || env.Equals("Local", StringComparison.OrdinalIgnoreCase);

        // ── Chế độ giả lập cho môi trường Development / Testing ────────────────────
        // Cho phép kiểm thử bằng Postman hoặc unit/integration test mà không cần đăng nhập Google qua trình duyệt
        if (isDevOrTest && (token.StartsWith("dev_google_", StringComparison.OrdinalIgnoreCase) || token.StartsWith("test_google_", StringComparison.OrdinalIgnoreCase)))
        {
            var parts = token.Split('_', 3);
            var email = parts.Length == 3 && parts[2].Contains('@') ? parts[2] : "student.fpt@fpt.edu.vn";
            var sub = "google-dev-sub-" + Math.Abs(email.GetHashCode());

            _logger.LogInformation("Using Dev Google SSO Mock for token {Token} -> Email: {Email}, Sub: {Sub}", token, email, sub);

            return new GoogleUserInfo
            {
                Subject = sub,
                Email = email,
                EmailVerified = true,
                Name = "Dev FPT User",
                HostedDomain = "fpt.edu.vn"
            };
        }

        // ── Xác thực thực tế với Google OAuth2 tokeninfo endpoint ──────────────────
        try
        {
            var response = await _httpClient.GetAsync($"https://oauth2.googleapis.com/tokeninfo?id_token={Uri.EscapeDataString(token)}", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning("Google token validation failed with status {StatusCode}: {ErrorBody}", response.StatusCode, errorBody);
                throw new UnauthorizedException("Google ID token validation failed. Token may be expired or invalid.");
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            // Kiểm tra các claim bắt buộc (sub và email) trong payload trả về từ Google
            if (!root.TryGetProperty("sub", out var subProp) || string.IsNullOrWhiteSpace(subProp.GetString()))
            {
                throw new UnauthorizedException("Invalid Google token payload: missing 'sub' claim.");
            }

            if (!root.TryGetProperty("email", out var emailProp) || string.IsNullOrWhiteSpace(emailProp.GetString()))
            {
                throw new UnauthorizedException("Invalid Google token payload: missing 'email' claim.");
            }

            var emailVerified = root.TryGetProperty("email_verified", out var evProp) &&
                                (evProp.ValueKind == JsonValueKind.True || (evProp.ValueKind == JsonValueKind.String && evProp.GetString() == "true"));

            var name = root.TryGetProperty("name", out var nameProp) ? nameProp.GetString() : null;
            var hd = root.TryGetProperty("hd", out var hdProp) ? hdProp.GetString() : null;

            // Đối chiếu claim "aud" với GOOGLE_CLIENT_ID cấu hình và ghi cảnh báo nếu không khớp
            var expectedClientId = _configuration["GOOGLE_CLIENT_ID"]
                ?? _configuration["Authentication:Google:ClientId"];

            if (!string.IsNullOrWhiteSpace(expectedClientId) && root.TryGetProperty("aud", out var audProp))
            {
                var aud = audProp.GetString();
                if (!string.Equals(aud, expectedClientId, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("Google token audience mismatch. Expected: {Expected}, Actual: {Actual}", expectedClientId, aud);
                }
            }

            return new GoogleUserInfo
            {
                Subject = subProp.GetString()!,
                Email = emailProp.GetString()!,
                EmailVerified = emailVerified,
                Name = name,
                HostedDomain = hd
            };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to connect to Google OAuth2 tokeninfo endpoint.");
            throw new IdentityException("Unable to reach Google OAuth2 service to verify token.", ex);
        }
    }
}
