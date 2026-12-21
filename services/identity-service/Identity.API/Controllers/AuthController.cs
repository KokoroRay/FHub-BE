using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Identity.Application.DTOs.Auth;
using Identity.Application.DTOs.Common;
using Identity.Application.Features.Commands.Auth.ProcessGoogleSsoLogin;
using Identity.Application.Features.Commands.Auth.ProcessLegacyEmailLogin;
using Identity.Application.Features.Commands.Auth.ProcessLegacyTwoFactor;
using Identity.Application.Features.Commands.Auth.ProcessLogoutSession;
using Identity.Application.Features.Commands.Auth.ProcessRefreshToken;
using Identity.Application.Features.Commands.Auth.RegisterUser;
using Identity.Application.Features.Commands.Auth.RequestPasswordRecovery;
using Identity.Application.Features.Commands.Auth.RequestRegisterOtp;
using Identity.Application.Features.Commands.Auth.ResetPassword;
using Identity.Application.Features.Queries.Auth.GetActiveSessionsAndDevices;
using Identity.Domain.Exceptions;

namespace Identity.API.Controllers;

// Controller xử lý toàn bộ luồng xác thực: đăng ký, đăng nhập, 2FA, Google SSO, refresh token, đăng xuất và khôi phục mật khẩu
[ApiController]
[Route("api/auth")]
[Route("api/identity/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // Yêu cầu gửi mã OTP xác thực đăng ký cho tài khoản sinh viên mới
    [HttpPost("register/request-otp")]
    public async Task<ActionResult<ApiResponse<RegisterOtpResponseDto>>> RequestRegisterOtp(
        [FromBody] RegisterOtpRequest request,
        CancellationToken cancellationToken)
    {
        var command = new RequestRegisterOtpCommand(
            Email: request.Email,
            IpAddress: GetClientIpAddress()
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<RegisterOtpResponseDto>.Ok(result, result.Message));
    }

    // Đăng ký tài khoản sinh viên/khách mới bằng Email & Mật khẩu kèm xác thực OTP
    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<LoginResponseDto>>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var command = new RegisterUserCommand(
            Email: request.Email,
            Password: request.Password,
            FullName: request.FullName,
            StudentCode: request.StudentCode ?? request.StudentId,
            Campus: request.Campus,
            DeviceFingerprint: request.DeviceFingerprint,
            DeviceName: request.DeviceName,
            DeviceType: request.DeviceType,
            OperatingSystem: request.OperatingSystem,
            Browser: request.Browser,
            IpAddress: GetClientIpAddress(),
            UserAgent: Request.Headers.UserAgent.ToString(),
            OtpCode: request.OtpCode
        );

        var result = await _mediator.Send(command, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<LoginResponseDto>.Created(result, "Account registered successfully."));
    }

    // Đăng nhập bằng Email & Mật khẩu cho mọi loại tài khoản (Admin, Student, Alumni, Staff)
    [HttpPost("login")]
    [HttpPost("login/legacy")]
    public async Task<ActionResult<ApiResponse<LoginResponseDto>>> Login(
        [FromBody] LegacyLoginRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ProcessLegacyEmailLoginCommand(
            Email: request.Email,
            Password: request.Password,
            DeviceFingerprint: request.DeviceFingerprint,
            DeviceName: request.DeviceName,
            DeviceType: request.DeviceType,
            OperatingSystem: request.OperatingSystem,
            Browser: request.Browser,
            IpAddress: GetClientIpAddress(),
            UserAgent: Request.Headers.UserAgent.ToString()
        );

        var result = await _mediator.Send(command, cancellationToken);
        var message = result.RequiresTwoFactor
            ? "Two-factor authentication required. Please verify with your 2FA code."
            : "Login successful.";

        return Ok(ApiResponse<LoginResponseDto>.Ok(result, message));
    }

    // Xác thực bước 2 (TOTP / Email OTP) để hoàn tất phiên đăng nhập
    [HttpPost("2fa/verify")]
    public async Task<ActionResult<ApiResponse<LoginResponseDto>>> VerifyTwoFactor(
        [FromBody] TwoFactorVerifyRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ProcessLegacyTwoFactorCommand(
            TwoFactorToken: request.TwoFactorToken,
            Code: request.Code,
            TrustDevice: request.TrustDevice,
            DeviceFingerprint: request.DeviceFingerprint,
            DeviceName: request.DeviceName,
            DeviceType: request.DeviceType,
            OperatingSystem: request.OperatingSystem,
            Browser: request.Browser,
            IpAddress: GetClientIpAddress(),
            UserAgent: Request.Headers.UserAgent.ToString()
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<LoginResponseDto>.Ok(result, "Two-factor authentication verified successfully."));
    }

    // Đăng nhập qua Google SSO bằng OpenID Connect ID Token
    [HttpPost("login/google")]
    public async Task<ActionResult<ApiResponse<LoginResponseDto>>> GoogleLogin(
        [FromBody] GoogleLoginRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ProcessGoogleSsoLoginCommand(
            IdToken: request.IdToken,
            DeviceFingerprint: request.DeviceFingerprint,
            DeviceName: request.DeviceName,
            DeviceType: request.DeviceType,
            OperatingSystem: request.OperatingSystem,
            Browser: request.Browser,
            IpAddress: GetClientIpAddress(),
            UserAgent: Request.Headers.UserAgent.ToString()
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<LoginResponseDto>.Ok(result, "Google SSO login successful."));
    }

    // Làm mới phiên đăng nhập: xoay vòng refresh token và cấp access token mới
    [HttpPost("refresh")]
    [HttpPost("refresh-token")]
    public async Task<ActionResult<ApiResponse<LoginResponseDto>>> RefreshToken(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ProcessRefreshTokenCommand(
            RefreshToken: request.RefreshToken,
            IpAddress: GetClientIpAddress(),
            UserAgent: Request.Headers.UserAgent.ToString()
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<LoginResponseDto>.Ok(result, "Token refreshed successfully."));
    }

    // Đăng xuất phiên hiện tại, một phiên cụ thể hoặc toàn bộ thiết bị (yêu cầu đã đăng nhập)
    [Authorize]
    [HttpPost("logout")]
    public async Task<ActionResult<ApiResponse>> Logout(
        [FromBody] LogoutRequest? request,
        CancellationToken cancellationToken)
    {
        var (userId, roles) = GetCurrentUserInfo();
        long? sessionId = request?.SessionId;

        // Nếu không truyền sessionId/refreshToken và không đăng xuất tất cả, mặc định lấy sid của phiên hiện tại
        if (sessionId == null && string.IsNullOrWhiteSpace(request?.RefreshToken) && request?.LogoutAllDevices != true)
        {
            sessionId = GetCurrentSessionId();
        }

        var command = new ProcessLogoutSessionCommand(
            CurrentUserId: userId,
            CurrentUserRoles: roles,
            SessionId: sessionId,
            RefreshToken: request?.RefreshToken,
            LogoutAllDevices: request?.LogoutAllDevices ?? false
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    // Yêu cầu khôi phục mật khẩu (gửi link/OTP đặt lại về email đã đăng ký)
    [HttpPost("password-recovery/request")]
    [HttpPost("forgot-password")]
    public async Task<ActionResult<ApiResponse<PasswordRecoveryResponseDto>>> RequestPasswordRecovery(
        [FromBody] PasswordRecoveryRequest request,
        CancellationToken cancellationToken)
    {
        var command = new RequestPasswordRecoveryCommand(
            Email: request.Email,
            IpAddress: GetClientIpAddress()
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<PasswordRecoveryResponseDto>.Ok(result, result.Message));
    }

    // Xác nhận đặt lại mật khẩu mới bằng mã/token khôi phục hợp lệ
    [HttpPost("password-recovery/reset")]
    [HttpPost("reset-password")]
    public async Task<ActionResult<ApiResponse>> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ResetPasswordCommand(
            Email: request.Email,
            ResetToken: request.ResetToken,
            NewPassword: request.NewPassword,
            ConfirmPassword: request.ConfirmPassword
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    // Lấy danh sách phiên đăng nhập và thiết bị đang hoạt động có phân trang (Admin có thể tra cứu theo userId)
    [Authorize]
    [HttpGet("sessions")]
    [HttpGet("devices")]
    public async Task<ActionResult<ApiResponse<PagedResult<UserSessionDto>>>> GetActiveSessions(
        [FromQuery] long? userId = null,
        [FromQuery] bool activeOnly = true,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var (currentUserId, roles) = GetCurrentUserInfo();
        var currentSessionId = GetCurrentSessionId();

        var query = new GetActiveSessionsAndDevicesQuery(
            CurrentUserId: currentUserId,
            CurrentUserRoles: roles,
            TargetUserId: userId,
            CurrentSessionId: currentSessionId,
            ActiveOnly: activeOnly,
            PageNumber: pageNumber,
            PageSize: pageSize
        );

        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    // ── Hàm hỗ trợ trích xuất thông tin từ JWT và HTTP Request ─────────────────

    // Đọc UserId (claim "sub") và danh sách vai trò (claim "role") của người dùng hiện tại
    private (long UserId, List<string> Roles) GetCurrentUserInfo()
    {
        var subClaim = User.FindFirst("sub")?.Value
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (!long.TryParse(subClaim, out var userId) || userId <= 0)
        {
            throw new UnauthorizedException("Invalid or missing user ID claim in token.");
        }

        var roles = User.FindAll("role")
            .Concat(User.FindAll(System.Security.Claims.ClaimTypes.Role))
            .Select(c => c.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return (userId, roles);
    }

    // Lấy SessionId hiện tại từ claim "sid" trong JWT nếu có
    private long? GetCurrentSessionId()
    {
        var sidClaim = User.FindFirst("sid")?.Value;
        return long.TryParse(sidClaim, out var sid) ? sid : null;
    }

    // Lấy địa chỉ IP thực của client (ưu tiên header X-Forwarded-For khi đi qua reverse proxy)
    private string? GetClientIpAddress()
    {
        if (Request.Headers.TryGetValue("X-Forwarded-For", out var forwarded))
        {
            var ip = forwarded.ToString().Split(',').FirstOrDefault()?.Trim();
            if (!string.IsNullOrWhiteSpace(ip)) return ip;
        }
        return HttpContext.Connection.RemoteIpAddress?.ToString();
    }
}

// ── Các model request cho AuthController ───────────────────────────────────────

// Payload yêu cầu đăng ký tài khoản mới
public record RegisterRequest(
    string Email,
    string Password,
    string FullName,
    string? StudentCode = null,
    string? StudentId = null,
    string? Campus = null,
    string? DeviceFingerprint = null,
    string? DeviceName = null,
    string? DeviceType = null,
    string? OperatingSystem = null,
    string? Browser = null,
    string? OtpCode = null
);

// Payload yêu cầu gửi mã OTP đăng ký
public record RegisterOtpRequest(
    string Email
);

// Payload đăng nhập bằng Email & Mật khẩu
public record LegacyLoginRequest(
    string Email,
    string Password,
    string? DeviceFingerprint = null,
    string? DeviceName = null,
    string? DeviceType = null,
    string? OperatingSystem = null,
    string? Browser = null
);

// Payload xác thực mã 2FA (TOTP hoặc Email OTP)
public record TwoFactorVerifyRequest(
    string TwoFactorToken,
    string Code,
    bool TrustDevice = false,
    string? DeviceFingerprint = null,
    string? DeviceName = null,
    string? DeviceType = null,
    string? OperatingSystem = null,
    string? Browser = null
);

// Payload đăng nhập Google SSO bằng ID Token
public record GoogleLoginRequest(
    string IdToken,
    string? DeviceFingerprint = null,
    string? DeviceName = null,
    string? DeviceType = null,
    string? OperatingSystem = null,
    string? Browser = null
);

// Payload đăng xuất phiên đăng nhập
public record LogoutRequest(
    long? SessionId = null,
    string? RefreshToken = null,
    bool LogoutAllDevices = false
);

// Payload yêu cầu khôi phục mật khẩu
public record PasswordRecoveryRequest(
    string Email
);

// Payload đặt lại mật khẩu mới
public record ResetPasswordRequest(
    string Email,
    string ResetToken,
    string NewPassword,
    string ConfirmPassword
);

// Payload làm mới access token bằng refresh token
public record RefreshTokenRequest(
    string RefreshToken
);
