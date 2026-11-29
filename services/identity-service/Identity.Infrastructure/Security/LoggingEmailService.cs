using Microsoft.Extensions.Logging;
using Identity.Application.Interfaces;

namespace Identity.Infrastructure.Security;

// Dịch vụ gửi email dạng ghi log ra console, dùng cho môi trường cục bộ hoặc kiểm thử không cần SMTP
public sealed class LoggingEmailService : IEmailService
{
    private readonly ILogger<LoggingEmailService> _logger;

    public LoggingEmailService(ILogger<LoggingEmailService> logger)
    {
        _logger = logger;
    }

    // Ghi log mã đặt lại mật khẩu thay cho gửi email thực
    public Task SendPasswordResetEmailAsync(string toEmail, string resetToken, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("==================================================================");
        _logger.LogInformation(" [EMAIL SERVICE] Password Reset Requested for: {ToEmail}", toEmail);
        _logger.LogInformation(" [EMAIL SERVICE] Reset Token: {ResetToken}", resetToken);
        _logger.LogInformation("==================================================================");

        return Task.CompletedTask;
    }

    // Ghi log mã OTP đăng ký tài khoản thay cho gửi email thực
    public Task SendRegistrationOtpEmailAsync(string toEmail, string otpCode, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("==================================================================");
        _logger.LogInformation(" [EMAIL SERVICE] Registration OTP Code for: {ToEmail}", toEmail);
        _logger.LogInformation(" [EMAIL SERVICE] OTP Code: {OtpCode}", otpCode);
        _logger.LogInformation("==================================================================");

        return Task.CompletedTask;
    }

    // Ghi log mã OTP xác thực 2 bước (2FA) thay cho gửi email thực
    public Task SendTwoFactorOtpEmailAsync(string toEmail, string otpCode, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("==================================================================");
        _logger.LogInformation(" [EMAIL SERVICE] 2FA OTP Code for: {ToEmail}", toEmail);
        _logger.LogInformation(" [EMAIL SERVICE] OTP Code: {OtpCode}", otpCode);
        _logger.LogInformation("==================================================================");

        return Task.CompletedTask;
    }
}
