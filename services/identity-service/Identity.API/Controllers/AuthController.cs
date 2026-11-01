using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Identity.Application.DTOs.Auth;
using Identity.Application.DTOs.Common;
using Identity.Application.Features.Commands.ProcessGoogleSsoLogin;
using Identity.Application.Features.Commands.ProcessLegacyEmailLogin;
using Identity.Application.Features.Commands.ProcessLegacyTwoFactor;
using Identity.Application.Features.Commands.ProcessLogoutSession;
using Identity.Application.Features.Commands.ProcessRefreshToken;
using Identity.Application.Features.Commands.RegisterUser;
using Identity.Application.Features.Commands.RequestPasswordRecovery;
using Identity.Application.Features.Commands.RequestRegisterOtp;
using Identity.Application.Features.Commands.ResetPassword;
using Identity.Application.Features.Queries.GetActiveSessionsAndDevices;
using Identity.Domain.Exceptions;

namespace Identity.API.Controllers;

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

    /// <summary>
    /// 0A. Request registration verification OTP for a new student account.
    /// </summary>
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

    /// <summary>
    /// 0B. Register new student / guest account via Email & Password with OTP verification.
    /// </summary>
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

    /// <summary>
    /// 1. Process Login via Legacy Email & Password.
    /// Supports Admin, Student, Alumni, School Representative, and Community Moderator accounts.
    /// </summary>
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

    /// <summary>
    /// 2. Process Legacy Two-Factor Authentication (TOTP / Email OTP).
    /// </summary>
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

    /// <summary>
    /// 3. Process Login via Google SSO (OpenID Connect / ID Token).
    /// </summary>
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

    /// <summary>
    /// 3B. Process Token Refresh (Rotates refresh token and issues a new access token).
    /// </summary>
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

    /// <summary>
    /// 4. Process Logout Session (Single session, current session, or all devices).
    /// </summary>
    [Authorize]
    [HttpPost("logout")]
    public async Task<ActionResult<ApiResponse>> Logout(
        [FromBody] LogoutRequest? request,
        CancellationToken cancellationToken)
    {
        var (userId, roles) = GetCurrentUserInfo();
        long? sessionId = request?.SessionId;

        // If no specific sessionId or refreshToken is provided and LogoutAllDevices is false,
        // use the current token's session ID (from the 'sid' claim)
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

    /// <summary>
    /// 5A. Process Password Recovery Request (Sends reset link/OTP to registered email).
    /// </summary>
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

    /// <summary>
    /// 5B. Process Password Reset Confirmation (Verifies reset token and updates password).
    /// </summary>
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

    /// <summary>
    /// 6. View Active Sessions & Devices List (Paginated).
    /// Authenticated users view their own sessions; Admins can query any target userId.
    /// </summary>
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

    // ── Helper Methods ─────────────────────────────────────────────────────────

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

    private long? GetCurrentSessionId()
    {
        var sidClaim = User.FindFirst("sid")?.Value;
        return long.TryParse(sidClaim, out var sid) ? sid : null;
    }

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

// ── Request Models ─────────────────────────────────────────────────────────────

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

public record RegisterOtpRequest(
    string Email
);

public record LegacyLoginRequest(
    string Email,
    string Password,
    string? DeviceFingerprint = null,
    string? DeviceName = null,
    string? DeviceType = null,
    string? OperatingSystem = null,
    string? Browser = null
);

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

public record GoogleLoginRequest(
    string IdToken,
    string? DeviceFingerprint = null,
    string? DeviceName = null,
    string? DeviceType = null,
    string? OperatingSystem = null,
    string? Browser = null
);

public record LogoutRequest(
    long? SessionId = null,
    string? RefreshToken = null,
    bool LogoutAllDevices = false
);

public record PasswordRecoveryRequest(
    string Email
);

public record ResetPasswordRequest(
    string Email,
    string ResetToken,
    string NewPassword,
    string ConfirmPassword
);

public record RefreshTokenRequest(
    string RefreshToken
);
