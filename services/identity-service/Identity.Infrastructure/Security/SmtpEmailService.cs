using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Identity.Application.Interfaces;

namespace Identity.Infrastructure.Security;

// Dịch vụ gửi email giao dịch (OTP đăng ký, đặt lại mật khẩu, 2FA) qua giao thức SMTP
public sealed class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IConfiguration configuration, ILogger<SmtpEmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    // Gửi email HTML chứa mã OTP đặt lại mật khẩu
    public async Task SendPasswordResetEmailAsync(string toEmail, string resetToken, CancellationToken cancellationToken = default)
    {
        var subject = "[FHub] Mã OTP đặt lại mật khẩu tài khoản của bạn";
        var htmlBody = $@"
<!DOCTYPE html>
<html lang=""vi"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Đặt lại mật khẩu FHub</title>
</head>
<body style=""margin: 0; padding: 0; background-color: #f1f5f9; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif;"">
    <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" style=""background-color: #f1f5f9; padding: 40px 10px;"">
        <tr>
            <td align=""center"">
                <table role=""presentation"" width=""100%"" max-width=""580"" style=""max-width: 580px; background-color: #ffffff; border-radius: 16px; overflow: hidden; box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.1), 0 2px 4px -2px rgba(0, 0, 0, 0.1); border: 1px solid #e2e8f0;"">
                    <!-- Brand Header -->
                    <tr>
                        <td style=""background: linear-gradient(135deg, #0076D1 0%, #005DA7 100%); padding: 32px 40px; text-align: center;"">
                            <h1 style=""margin: 0; font-size: 26px; font-weight: 900; color: #ffffff; letter-spacing: -0.5px;"">
                                FHub <span style=""font-size: 11px; background: rgba(255, 255, 255, 0.2); padding: 2px 6px; border-radius: 4px; vertical-align: middle;"">EDU</span>
                            </h1>
                            <p style=""margin: 6px 0 0 0; font-size: 13px; color: #dbeafe;"">Mạng xã hội học thuật sinh viên & cựu sinh viên FPT</p>
                        </td>
                    </tr>
                    <!-- Main Content -->
                    <tr>
                        <td style=""padding: 36px 40px;"">
                            <h2 style=""margin: 0 0 16px 0; font-size: 20px; font-weight: 700; color: #0f172a;"">Xin chào bạn,</h2>
                            <p style=""margin: 0 0 20px 0; font-size: 14px; line-height: 1.6; color: #475569;"">
                                Chúng tôi nhận được yêu cầu đặt lại mật khẩu cho tài khoản FHub liên kết với email <strong>{toEmail}</strong>.
                            </p>
                            <p style=""margin: 0 0 12px 0; font-size: 14px; line-height: 1.6; color: #475569;"">
                                Dưới đây là mã xác thực OTP (6 chữ số) của bạn để hoàn tất đặt lại mật khẩu mới:
                            </p>
                            
                            <!-- Token / OTP Box -->
                            <div style=""background-color: #f8fafc; border: 2px dashed #0076D1; border-radius: 12px; padding: 20px; text-align: center; margin: 24px 0;"">
                                <span style=""display: inline-block; font-family: 'Courier New', Courier, monospace; font-size: 32px; font-weight: 800; color: #0076D1; letter-spacing: 6px;"">
                                    {resetToken}
                                </span>
                            </div>

                            <p style=""margin: 0 0 12px 0; font-size: 13px; line-height: 1.5; color: #64748b;"">
                                ⏱️ Mã xác thực này có hiệu lực trong vòng <strong>15 phút</strong>. Sau thời gian này, mã sẽ tự động vô hiệu lực.
                            </p>
                            <p style=""margin: 0 0 24px 0; font-size: 13px; line-height: 1.5; color: #64748b;"">
                                🔒 Nếu bạn không thực hiện yêu cầu này, vui lòng bỏ qua email hoặc đổi mật khẩu để bảo vệ an toàn cho tài khoản.
                            </p>

                            <hr style=""border: none; border-top: 1px solid #e2e8f0; margin: 28px 0;"">

                            <p style=""margin: 0; font-size: 12px; color: #94a3b8; text-align: center; line-height: 1.5;"">
                                Email được gửi tự động từ hệ thống FHub Service Core.<br>
                                Mọi thắc mắc vui lòng liên hệ: <a href=""mailto:contact@fhub.com.vn"" style=""color: #0076D1; text-decoration: none;"">contact@fhub.com.vn</a>
                            </p>
                        </td>
                    </tr>
                </table>
            </td>
        </tr>
    </table>
</body>
</html>";

        await SendEmailInternalAsync(toEmail, subject, htmlBody, resetToken, "Password Reset", cancellationToken);
    }

    // Gửi email HTML chứa mã OTP xác thực đăng ký tài khoản mới
    public async Task SendRegistrationOtpEmailAsync(string toEmail, string otpCode, CancellationToken cancellationToken = default)
    {
        var subject = "[FHub] Mã xác thực đăng ký tài khoản mới của bạn";
        var htmlBody = $@"
<!DOCTYPE html>
<html lang=""vi"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Xác thực đăng ký FHub</title>
</head>
<body style=""margin: 0; padding: 0; background-color: #f1f5f9; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif;"">
    <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" style=""background-color: #f1f5f9; padding: 40px 10px;"">
        <tr>
            <td align=""center"">
                <table role=""presentation"" width=""100%"" max-width=""580"" style=""max-width: 580px; background-color: #ffffff; border-radius: 16px; overflow: hidden; box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.1), 0 2px 4px -2px rgba(0, 0, 0, 0.1); border: 1px solid #e2e8f0;"">
                    <!-- Brand Header -->
                    <tr>
                        <td style=""background: linear-gradient(135deg, #0076D1 0%, #005DA7 100%); padding: 32px 40px; text-align: center;"">
                            <h1 style=""margin: 0; font-size: 26px; font-weight: 900; color: #ffffff; letter-spacing: -0.5px;"">
                                FHub <span style=""font-size: 11px; background: rgba(255, 255, 255, 0.2); padding: 2px 6px; border-radius: 4px; vertical-align: middle;"">EDU</span>
                            </h1>
                            <p style=""margin: 6px 0 0 0; font-size: 13px; color: #dbeafe;"">Mạng xã hội học thuật sinh viên & cựu sinh viên FPT</p>
                        </td>
                    </tr>
                    <!-- Main Content -->
                    <tr>
                        <td style=""padding: 36px 40px;"">
                            <h2 style=""margin: 0 0 16px 0; font-size: 20px; font-weight: 700; color: #0f172a;"">Chào mừng bạn gia nhập FHub!</h2>
                            <p style=""margin: 0 0 20px 0; font-size: 14px; line-height: 1.6; color: #475569;"">
                                Chúng tôi nhận được yêu cầu đăng ký tài khoản sinh viên FHub bằng email <strong>{toEmail}</strong>.
                            </p>
                            <p style=""margin: 0 0 12px 0; font-size: 14px; line-height: 1.6; color: #475569;"">
                                Dưới đây là mã xác thực OTP (6 chữ số) của bạn để hoàn tất xác minh và kích hoạt tài khoản:
                            </p>
                            
                            <!-- Token / OTP Box -->
                            <div style=""background-color: #f8fafc; border: 2px dashed #0076D1; border-radius: 12px; padding: 20px; text-align: center; margin: 24px 0;"">
                                <span style=""display: inline-block; font-family: 'Courier New', Courier, monospace; font-size: 32px; font-weight: 800; color: #0076D1; letter-spacing: 6px;"">
                                    {otpCode}
                                </span>
                            </div>

                            <p style=""margin: 0 0 12px 0; font-size: 13px; line-height: 1.5; color: #64748b;"">
                                ⏱️ Mã xác thực này có hiệu lực trong vòng <strong>10 phút</strong>. Sau thời gian này, mã sẽ tự động vô hiệu lực.
                            </p>
                            <p style=""margin: 0 0 24px 0; font-size: 13px; line-height: 1.5; color: #64748b;"">
                                🔒 Tuyệt đối không chia sẻ mã này với bất kỳ ai để bảo vệ quyền truy cập tài khoản của bạn.
                            </p>

                            <hr style=""border: none; border-top: 1px solid #e2e8f0; margin: 28px 0;"">

                            <p style=""margin: 0; font-size: 12px; color: #94a3b8; text-align: center; line-height: 1.5;"">
                                Email được gửi tự động từ hệ thống FHub Service Core.<br>
                                Mọi thắc mắc vui lòng liên hệ: <a href=""mailto:contact@fhub.com.vn"" style=""color: #0076D1; text-decoration: none;"">contact@fhub.com.vn</a>
                            </p>
                        </td>
                    </tr>
                </table>
            </td>
        </tr>
    </table>
</body>
</html>";

        await SendEmailInternalAsync(toEmail, subject, htmlBody, otpCode, "Registration OTP", cancellationToken);
    }

    // Gửi email HTML chứa mã OTP xác thực 2 bước (2FA)
    public async Task SendTwoFactorOtpEmailAsync(string toEmail, string otpCode, CancellationToken cancellationToken = default)
    {
        var subject = "[FHub] Mã xác thực đăng nhập 2 bước (2FA OTP)";
        var htmlBody = $@"
<!DOCTYPE html>
<html lang=""vi"">
<head>
    <meta charset=""UTF-8"">
    <title>Mã xác thực 2FA FHub</title>
</head>
<body style=""margin: 0; padding: 20px; background-color: #f8fafc; font-family: sans-serif;"">
    <div style=""max-width: 500px; margin: 0 auto; background: #fff; padding: 30px; border-radius: 12px; border: 1px solid #e2e8f0;"">
        <h2 style=""color: #0076D1; margin-top: 0;"">Mã xác thực 2 bước FHub</h2>
        <p>Mã xác thực 2FA của bạn là:</p>
        <div style=""background: #eff6ff; padding: 16px; text-align: center; font-size: 28px; font-weight: bold; letter-spacing: 4px; color: #0076D1; border-radius: 8px;"">
            {otpCode}
        </div>
        <p style=""font-size: 12px; color: #64748b; margin-top: 20px;"">Mã này có hiệu lực trong 5 phút. Tuyệt đối không chia sẻ mã này với bất kỳ ai.</p>
    </div>
</body>
</html>";

        await SendEmailInternalAsync(toEmail, subject, htmlBody, otpCode, "2FA OTP", cancellationToken);
    }

    // Đọc cấu hình SMTP, gửi email HTML và ghi log dự phòng (không ném lỗi ra ngoài khi môi trường offline)
    private async Task SendEmailInternalAsync(
        string toEmail,
        string subject,
        string htmlBody,
        string tokenOrCode,
        string purpose,
        CancellationToken cancellationToken)
    {
        // Ghi log dự phòng phục vụ kiểm toán và theo dõi mã OTP ở môi trường phát triển
        _logger.LogInformation("==================================================================");
        _logger.LogInformation(" [EMAIL SERVICE] {Purpose} for: {ToEmail}", purpose, toEmail);
        _logger.LogInformation(" [EMAIL SERVICE] Token / Code: {TokenOrCode}", tokenOrCode);
        _logger.LogInformation("==================================================================");

        // Đọc thông số máy chủ SMTP từ biến môi trường hoặc appsettings
        var host = _configuration["SMTP_HOST"]
            ?? _configuration["Smtp:Host"]
            ?? "smtp-relay.brevo.com";

        var portStr = _configuration["SMTP_PORT"]
            ?? _configuration["Smtp:Port"]
            ?? "587";
        _ = int.TryParse(portStr, out var port);
        if (port <= 0) port = 587;

        var user = _configuration["SMTP_USER"]
            ?? _configuration["Smtp:User"];

        var password = _configuration["SMTP_PASSWORD"]
            ?? _configuration["Smtp:Password"];

        var fromEmail = _configuration["SMTP_FROM_EMAIL"]
            ?? _configuration["Smtp:FromEmail"]
            ?? "contact@fhub.com.vn";

        var fromName = _configuration["SMTP_FROM_NAME"]
            ?? _configuration["Smtp:FromName"]
            ?? "FHub Education Network";

        // Bỏ qua bước gửi SMTP thực nếu chưa cấu hình đầy đủ thông tin đăng nhập
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password))
        {
            _logger.LogWarning("[SmtpEmailService] SMTP credentials missing. Email delivery skipped; logged to console.");
            return;
        }

        try
        {
            using var client = new SmtpClient(host, port)
            {
                EnableSsl = true,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(user.Trim(), password.Trim()),
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Timeout = 15000 // Giới hạn thời gian chờ 15 giây
            };

            using var message = new MailMessage
            {
                From = new MailAddress(fromEmail.Trim(), fromName, Encoding.UTF8),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true,
                BodyEncoding = Encoding.UTF8,
                SubjectEncoding = Encoding.UTF8
            };
            message.To.Add(new MailAddress(toEmail.Trim()));

            await client.SendMailAsync(message, cancellationToken);
            _logger.LogInformation("[SmtpEmailService] Successfully sent {Purpose} email to {ToEmail} via {Host}:{Port} (Sender: {From})",
                purpose, toEmail, host, port, fromEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SmtpEmailService] Failed to send {Purpose} email to {ToEmail} via {Host}:{Port}.",
                purpose, toEmail, host, port);
            // Không ném lại ngoại lệ để tránh làm gián đoạn luồng người dùng ở môi trường phát triển/offline
        }
    }
}
