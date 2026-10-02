using MediatR;
using Identity.Application.DTOs.Auth;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.ProcessLegacyEmailLogin;

public sealed record ProcessLegacyEmailLoginCommand(
    string Email,
    string Password,
    string? DeviceFingerprint = null,
    string? DeviceName = null,
    string? DeviceType = null,
    string? OperatingSystem = null,
    string? Browser = null,
    string? IpAddress = null,
    string? UserAgent = null
) : IRequest<LoginResponseDto>;

public sealed class ProcessLegacyEmailLoginCommandHandler : IRequestHandler<ProcessLegacyEmailLoginCommand, LoginResponseDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IUserDeviceRepository _deviceRepository;
    private readonly IAuthTokenRepository _tokenRepository;
    private readonly ILoginAttemptRepository _loginAttemptRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly ITwoFactorService _twoFactorService;
    private readonly IEmailService _emailService;

    public ProcessLegacyEmailLoginCommandHandler(
        IUserRepository userRepository,
        IUserSessionRepository sessionRepository,
        IUserDeviceRepository deviceRepository,
        IAuthTokenRepository tokenRepository,
        ILoginAttemptRepository loginAttemptRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        ITwoFactorService twoFactorService,
        IEmailService emailService)
    {
        _userRepository = userRepository;
        _sessionRepository = sessionRepository;
        _deviceRepository = deviceRepository;
        _tokenRepository = tokenRepository;
        _loginAttemptRepository = loginAttemptRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _twoFactorService = twoFactorService;
        _emailService = emailService;
    }

    public async Task<LoginResponseDto> Handle(ProcessLegacyEmailLoginCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await _userRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);

        if (user == null || user.DeletedAt != null)
        {
            await RecordAttemptAsync(null, request.Email, false, "USER_NOT_FOUND", request, cancellationToken);
            throw new UnauthorizedException("Invalid email or password.");
        }

        if (user.IsLockedOut())
        {
            await RecordAttemptAsync(user.UserId, request.Email, false, "ACCOUNT_LOCKED", request, cancellationToken);
            throw new AccountLockedException(user.LockedUntil, $"Account is locked until {user.LockedUntil:yyyy-MM-dd HH:mm:ss} UTC due to multiple failed login attempts.");
        }

        if (user.LockedUntil.HasValue && user.LockedUntil.Value <= DateTime.UtcNow)
        {
            user.ResetFailedLogin();
        }

        if (!user.IsActive())
        {
            await RecordAttemptAsync(user.UserId, request.Email, false, $"ACCOUNT_{user.AccountStatus}", request, cancellationToken);
            throw new ForbiddenException($"Account status is {user.AccountStatus}. Please contact support.");
        }

        if (string.IsNullOrEmpty(user.PasswordHash) || !_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            user.RecordFailedLogin(maxFailedAttempts: 5, lockoutMinutes: 15);
            await RecordAttemptAsync(user.UserId, request.Email, false, "INVALID_PASSWORD", request, cancellationToken);
            await _userRepository.SaveChangesAsync(cancellationToken);

            if (user.IsLockedOut())
            {
                throw new AccountLockedException(user.LockedUntil, $"Account has been locked until {user.LockedUntil:yyyy-MM-dd HH:mm:ss} UTC due to 5 consecutive failed login attempts.");
            }

            throw new UnauthorizedException("Invalid email or password.");
        }

        // Credentials valid -> reset failure counters
        user.ResetFailedLogin();

        var directRoles = await _userRepository.GetRolesByUserIdAsync(user.UserId, cancellationToken);
        var effectiveRoles = RoleConstants.ResolveEffectiveRoles(directRoles).ToList();

        var userInfo = new UserInfoDto
        {
            UserId = user.UserId,
            Email = user.Email,
            StudentCode = user.StudentCode,
            Roles = effectiveRoles,
            AccountStatus = user.AccountStatus,
            EmailVerified = user.EmailVerifiedAt.HasValue
        };

        // Branch 2FA
        if (user.TwoFactorEnabled)
        {
            var (plainToken, tokenHash) = _twoFactorService.GenerateChallengeToken();

            var challengeToken = new AuthToken
            {
                UserId = user.UserId,
                TokenType = AuthTokenTypes.TwoFactorChallenge,
                TokenHash = tokenHash,
                ExpiresAt = DateTime.UtcNow.AddMinutes(5),
                AttemptCount = 0,
                RequestedIpAddress = request.IpAddress,
                CreatedAt = DateTime.UtcNow
            };

            await _tokenRepository.AddAsync(challengeToken, cancellationToken);

            var method = string.IsNullOrWhiteSpace(user.TwoFactorMethod) ? TwoFactorMethods.Totp : user.TwoFactorMethod;

            if (method.Equals(TwoFactorMethods.EmailOtp, StringComparison.OrdinalIgnoreCase))
            {
                var otp = _twoFactorService.GenerateEmailOtp();
                user.TwoFactorSecretEncrypted = _passwordHasher.HashPassword(otp);
                await _emailService.SendTwoFactorOtpEmailAsync(user.Email, otp, cancellationToken);
            }

            await RecordAttemptAsync(user.UserId, request.Email, true, "2FA_CHALLENGE_REQUIRED", request, cancellationToken);
            await _userRepository.SaveChangesAsync(cancellationToken);

            return new LoginResponseDto
            {
                RequiresTwoFactor = true,
                TwoFactorToken = plainToken,
                TwoFactorMethod = method,
                User = userInfo
            };
        }

        // 2FA Not Enabled -> Issue Session & Tokens
        var fingerprint = !string.IsNullOrWhiteSpace(request.DeviceFingerprint)
            ? request.DeviceFingerprint.Trim()
            : "browser-default-" + (request.UserAgent?.GetHashCode() ?? 0);

        var device = await _deviceRepository.GetByUserAndFingerprintAsync(user.UserId, fingerprint, cancellationToken);
        if (device == null)
        {
            device = new UserDevice
            {
                UserId = user.UserId,
                DeviceFingerprint = fingerprint,
                DeviceName = request.DeviceName ?? "Standard Browser",
                DeviceType = request.DeviceType ?? "Desktop",
                OperatingSystem = request.OperatingSystem,
                Browser = request.Browser,
                IsTrusted = false,
                FirstSeenAt = DateTime.UtcNow,
                LastSeenAt = DateTime.UtcNow
            };
            await _deviceRepository.AddAsync(device, cancellationToken);
            await _deviceRepository.SaveChangesAsync(cancellationToken);
        }
        else
        {
            device.Touch(request.DeviceName, request.DeviceType, request.OperatingSystem, request.Browser);
            await _deviceRepository.SaveChangesAsync(cancellationToken);
        }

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

        var accessToken = _jwtTokenGenerator.GenerateAccessToken(user, effectiveRoles, session.SessionId);
        user.LastLoginAt = DateTime.UtcNow;

        await RecordAttemptAsync(user.UserId, request.Email, true, null, request, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return new LoginResponseDto
        {
            RequiresTwoFactor = false,
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresInSeconds = _jwtTokenGenerator.AccessTokenExpirationSeconds,
            SessionId = session.SessionId,
            User = userInfo
        };
    }

    private async Task RecordAttemptAsync(
        long? userId,
        string identifier,
        bool success,
        string? failureReason,
        ProcessLegacyEmailLoginCommand request,
        CancellationToken cancellationToken)
    {
        var attempt = new LoginAttempt
        {
            UserId = userId,
            AttemptedIdentifier = identifier,
            LoginMethod = LoginMethods.LegacyEmail,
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
