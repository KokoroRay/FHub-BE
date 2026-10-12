using MediatR;
using Identity.Application.DTOs.Auth;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.ProcessLegacyTwoFactor;

public sealed record ProcessLegacyTwoFactorCommand(
    string TwoFactorToken,
    string Code,
    bool TrustDevice = false,
    string? DeviceFingerprint = null,
    string? DeviceName = null,
    string? DeviceType = null,
    string? OperatingSystem = null,
    string? Browser = null,
    string? IpAddress = null,
    string? UserAgent = null
) : IRequest<LoginResponseDto>;

public sealed class ProcessLegacyTwoFactorCommandHandler : IRequestHandler<ProcessLegacyTwoFactorCommand, LoginResponseDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IUserDeviceRepository _deviceRepository;
    private readonly IAuthTokenRepository _tokenRepository;
    private readonly ILoginAttemptRepository _loginAttemptRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly ITwoFactorService _twoFactorService;

    public ProcessLegacyTwoFactorCommandHandler(
        IUserRepository userRepository,
        IUserSessionRepository sessionRepository,
        IUserDeviceRepository deviceRepository,
        IAuthTokenRepository tokenRepository,
        ILoginAttemptRepository loginAttemptRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        ITwoFactorService twoFactorService)
    {
        _userRepository = userRepository;
        _sessionRepository = sessionRepository;
        _deviceRepository = deviceRepository;
        _tokenRepository = tokenRepository;
        _loginAttemptRepository = loginAttemptRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _twoFactorService = twoFactorService;
    }

    public async Task<LoginResponseDto> Handle(ProcessLegacyTwoFactorCommand request, CancellationToken cancellationToken)
    {
        var tokenHash = _jwtTokenGenerator.HashToken(request.TwoFactorToken.Trim());
        var challengeToken = await _tokenRepository.GetByTokenHashAsync(tokenHash, AuthTokenTypes.TwoFactorChallenge, cancellationToken);

        if (challengeToken == null || !challengeToken.IsValid())
        {
            await RecordAttemptAsync(null, "2FA_CHALLENGE", false, "INVALID_OR_EXPIRED_2FA_TOKEN", request, cancellationToken);
            throw new UnauthorizedException("Invalid or expired two-factor challenge token. Please log in again.");
        }

        if (challengeToken.AttemptCount >= 5)
        {
            challengeToken.Revoke();
            await _tokenRepository.SaveChangesAsync(cancellationToken);
            await RecordAttemptAsync(challengeToken.UserId, "2FA_CHALLENGE", false, "MAX_2FA_ATTEMPTS_EXCEEDED", request, cancellationToken);
            throw new UnauthorizedException("Maximum two-factor verification attempts exceeded. Please log in again.");
        }

        if (!challengeToken.UserId.HasValue)
        {
            challengeToken.Revoke();
            await _tokenRepository.SaveChangesAsync(cancellationToken);
            await RecordAttemptAsync(null, "2FA_CHALLENGE", false, "TOKEN_HAS_NO_USER", request, cancellationToken);
            throw new UnauthorizedException("Invalid two-factor challenge token.");
        }

        var user = await _userRepository.GetByIdAsync(challengeToken.UserId.Value, cancellationToken);
        if (user == null || !user.IsActive())
        {
            challengeToken.Revoke();
            await _tokenRepository.SaveChangesAsync(cancellationToken);
            await RecordAttemptAsync(challengeToken.UserId, "2FA_CHALLENGE", false, "USER_INACTIVE_OR_NOT_FOUND", request, cancellationToken);
            throw new ForbiddenException("User account is inactive or not found.");
        }

        // Verify OTP code
        var cleanCode = request.Code.Trim();
        var isValidCode = false;
        var method = string.IsNullOrWhiteSpace(user.TwoFactorMethod) ? TwoFactorMethods.Totp : user.TwoFactorMethod;

        if (method.Equals(TwoFactorMethods.EmailOtp, StringComparison.OrdinalIgnoreCase))
        {
            if (!string.IsNullOrEmpty(user.TwoFactorSecretEncrypted))
            {
                isValidCode = _passwordHasher.VerifyPassword(cleanCode, user.TwoFactorSecretEncrypted);
            }
        }
        else
        {
            // TOTP RFC 6238
            if (!string.IsNullOrEmpty(user.TwoFactorSecretEncrypted))
            {
                isValidCode = _twoFactorService.ValidateTotpCode(user.TwoFactorSecretEncrypted, cleanCode);
            }
        }

        if (!isValidCode)
        {
            challengeToken.AttemptCount++;
            if (challengeToken.AttemptCount >= 5)
            {
                challengeToken.Revoke();
            }
            await _tokenRepository.SaveChangesAsync(cancellationToken);
            await RecordAttemptAsync(user.UserId, user.Email, false, "INVALID_2FA_CODE", request, cancellationToken);

            var remaining = Math.Max(0, 5 - challengeToken.AttemptCount);
            throw new UnauthorizedException($"Invalid verification code. {remaining} attempt(s) remaining.");
        }

        // Success -> Mark challenge used
        challengeToken.MarkUsed();
        await _tokenRepository.SaveChangesAsync(cancellationToken);

        // Upsert device
        var fingerprint = !string.IsNullOrWhiteSpace(request.DeviceFingerprint)
            ? request.DeviceFingerprint.Trim()
            : "browser-2fa-" + (request.UserAgent?.GetHashCode() ?? 0);

        var device = await _deviceRepository.GetByUserAndFingerprintAsync(user.UserId, fingerprint, cancellationToken);
        if (device == null)
        {
            device = new UserDevice
            {
                UserId = user.UserId,
                DeviceFingerprint = fingerprint,
                DeviceName = request.DeviceName ?? "Standard Browser (2FA)",
                DeviceType = request.DeviceType ?? "Desktop",
                OperatingSystem = request.OperatingSystem,
                Browser = request.Browser,
                IsTrusted = request.TrustDevice,
                FirstSeenAt = DateTime.UtcNow,
                LastSeenAt = DateTime.UtcNow
            };
            await _deviceRepository.AddAsync(device, cancellationToken);
            await _deviceRepository.SaveChangesAsync(cancellationToken);
        }
        else
        {
            device.Touch(request.DeviceName, request.DeviceType, request.OperatingSystem, request.Browser);
            if (request.TrustDevice)
            {
                device.IsTrusted = true;
            }
            await _deviceRepository.SaveChangesAsync(cancellationToken);
        }

        // Create Session
        var (refreshToken, refreshTokenHash) = _jwtTokenGenerator.GenerateRefreshToken();
        var session = new UserSession
        {
            UserId = user.UserId,
            DeviceId = device.DeviceId,
            RefreshTokenHash = refreshTokenHash,
            RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7),
            IpAddress = request.IpAddress,
            UserAgent = request.UserAgent,
            CreatedAt = DateTime.UtcNow,
            LastActiveAt = DateTime.UtcNow
        };
        await _sessionRepository.AddAsync(session, cancellationToken);
        await _sessionRepository.SaveChangesAsync(cancellationToken);

        // Roles & Claims
        var directRoles = await _userRepository.GetRolesByUserIdAsync(user.UserId, cancellationToken);
        var effectiveRoles = RoleConstants.ResolveEffectiveRoles(directRoles).ToList();

        var accessToken = _jwtTokenGenerator.GenerateAccessToken(user, effectiveRoles, session.SessionId);
        user.LastLoginAt = DateTime.UtcNow;

        await RecordAttemptAsync(user.UserId, user.Email, true, null, request, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return new LoginResponseDto
        {
            RequiresTwoFactor = false,
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresInSeconds = _jwtTokenGenerator.AccessTokenExpirationSeconds,
            SessionId = session.SessionId,
            User = new UserInfoDto
            {
                UserId = user.UserId,
                Email = user.Email,
                StudentCode = user.StudentCode,
                Roles = effectiveRoles,
                AccountStatus = user.AccountStatus,
                EmailVerified = user.EmailVerifiedAt.HasValue
            }
        };
    }

    private async Task RecordAttemptAsync(
        long? userId,
        string identifier,
        bool success,
        string? failureReason,
        ProcessLegacyTwoFactorCommand request,
        CancellationToken cancellationToken)
    {
        var attempt = new LoginAttempt
        {
            UserId = userId,
            AttemptedIdentifier = identifier,
            LoginMethod = LoginMethods.TwoFactor,
            IpAddress = request.IpAddress,
            UserAgent = request.UserAgent,
            DeviceFingerprint = request.DeviceFingerprint,
            IsSuccessful = success,
            FailureReason = failureReason,
            AttemptedAt = DateTime.UtcNow
        };
        await _loginAttemptRepository.AddAsync(attempt, cancellationToken);
    }
}
