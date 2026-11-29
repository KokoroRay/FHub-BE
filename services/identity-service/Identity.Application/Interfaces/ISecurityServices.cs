using Identity.Domain.Entities;

namespace Identity.Application.Interfaces;

// Dịch vụ băm và kiểm tra mật khẩu.
public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string passwordHash);
}

// Dịch vụ sinh JWT access token, refresh token và băm token.
public interface IJwtTokenGenerator
{
    string GenerateAccessToken(User user, IEnumerable<string> effectiveRoles, long sessionId);
    string GenerateAccessTokenForStaff(Staff staff, IEnumerable<string> effectiveRoles, long sessionId);
    (string Token, string TokenHash) GenerateRefreshToken();
    string HashToken(string token);
    int AccessTokenExpirationSeconds { get; }
}

// Dịch vụ xử lý xác thực hai lớp (TOTP, Email OTP và mã khôi phục mật khẩu).
public interface ITwoFactorService
{
    string GenerateSecret();
    bool ValidateTotpCode(string secret, string code);
    string GenerateEmailOtp();
    (string PlainToken, string TokenHash) GenerateChallengeToken();
    (string PlainOtp, string OtpHash) GeneratePasswordResetOtp()
    {
        var otp = GenerateEmailOtp();
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(otp))).ToLowerInvariant();
        return (otp, hash);
    }
}

// Thông tin tài khoản Google trích xuất từ ID token sau khi xác thực.
public record GoogleUserInfo
{
    public string Subject { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public bool EmailVerified { get; init; }
    public string? Name { get; init; }
    public string? HostedDomain { get; init; }
}

// Dịch vụ xác thực Google ID token.
public interface IGoogleTokenValidator
{
    Task<GoogleUserInfo> ValidateAsync(string idToken, CancellationToken cancellationToken = default);
}

// Dịch vụ gửi email xác thực (đặt lại mật khẩu, OTP 2FA, OTP đăng ký).
public interface IEmailService
{
    Task SendPasswordResetEmailAsync(string toEmail, string resetToken, CancellationToken cancellationToken = default);
    Task SendTwoFactorOtpEmailAsync(string toEmail, string otpCode, CancellationToken cancellationToken = default);
    Task SendRegistrationOtpEmailAsync(string toEmail, string otpCode, CancellationToken cancellationToken = default);
}

// Dịch vụ lưu trữ và kiểm tra mã OTP dùng cho luồng đăng ký tài khoản.
public interface IRegistrationOtpService
{
    void StoreOtp(string email, string plainOtp, string otpHash, TimeSpan? expiry = null);
    bool ValidateAndConsumeOtp(string email, string otpCode);
    bool HasActiveOtp(string email);
}
