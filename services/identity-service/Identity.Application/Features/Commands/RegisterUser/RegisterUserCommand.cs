using System.Text.RegularExpressions;
using MediatR;
using Identity.Application.DTOs.Auth;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;
using Identity.Application.Validators;

namespace Identity.Application.Features.Commands.RegisterUser;

public sealed record RegisterUserCommand(
    string Email,
    string Password,
    string FullName,
    string? StudentCode = null,
    string? Campus = null,
    string? DeviceFingerprint = null,
    string? DeviceName = null,
    string? DeviceType = null,
    string? OperatingSystem = null,
    string? Browser = null,
    string? IpAddress = null,
    string? UserAgent = null,
    string? OtpCode = null
) : IRequest<LoginResponseDto>;

public sealed partial class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, LoginResponseDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IUserDeviceRepository _deviceRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IRegistrationOtpService? _registrationOtpService;

    public RegisterUserCommandHandler(
        IUserRepository userRepository,
        IUserSessionRepository sessionRepository,
        IUserDeviceRepository deviceRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IRegistrationOtpService? registrationOtpService = null)
    {
        _userRepository = userRepository;
        _sessionRepository = sessionRepository;
        _deviceRepository = deviceRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _registrationOtpService = registrationOtpService;
    }

    public async Task<LoginResponseDto> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            throw new IdentityValidationException(nameof(request.Email), "Email is required.");
        }

        if (!RegisterUserValidator.IsValidFptEmail(request.Email))
        {
            throw new IdentityValidationException(nameof(request.Email), "Chỉ cho phép đăng ký tài khoản bằng email FPT (@fpt.edu.vn, @fe.edu.vn) hoặc định dạng Gmail K19+ ([Ten].[MSSV]@gmail.com).");
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
        {
            throw new IdentityValidationException(nameof(request.Password), "Password must be at least 6 characters.");
        }

        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            throw new IdentityValidationException(nameof(request.FullName), "Full name is required.");
        }

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();

        // Validate registration OTP if OTP service is available
        if (_registrationOtpService != null)
        {
            if (string.IsNullOrWhiteSpace(request.OtpCode))
            {
                if (_registrationOtpService.HasActiveOtp(normalizedEmail))
                {
                    throw new IdentityValidationException(nameof(request.OtpCode), "Vui lòng nhập mã OTP xác thực đã được gửi đến email của bạn.");
                }
            }
            else
            {
                if (!_registrationOtpService.ValidateAndConsumeOtp(normalizedEmail, request.OtpCode.Trim()))
                {
                    throw new IdentityValidationException(nameof(request.OtpCode), "Mã OTP không chính xác hoặc đã hết hạn. Vui lòng kiểm tra lại.");
                }
            }
        }

        var existing = await _userRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        var now = DateTime.UtcNow;
        var passwordHash = _passwordHasher.HashPassword(request.Password.Trim());

        User user;

        if (existing != null)
        {
            if (!string.IsNullOrEmpty(existing.PasswordHash))
            {
                throw new ConflictException("Email này đã được đăng ký tài khoản trên hệ thống. Vui lòng quay lại đăng nhập hoặc dùng tính năng Quên mật khẩu.");
            }

            // User previously registered/logged in via Google SSO without a password.
            // Allow setting their password and completing profile setup seamlessly!
            existing.PasswordHash = passwordHash;
            existing.PasswordChangedAt = now;
            existing.UpdatedAt = now;
            if (existing.DeletedAt != null)
            {
                existing.DeletedAt = null;
            }
            existing.AccountStatus = AccountStatusConstants.Active;

            if (string.IsNullOrEmpty(existing.StudentCode) && !string.IsNullOrWhiteSpace(request.StudentCode))
            {
                existing.StudentCode = request.StudentCode.Trim().ToUpperInvariant();
            }

            user = existing;
            await _userRepository.SaveChangesAsync(cancellationToken);
        }
        else
        {
            // Student code resolution
            var studentCode = !string.IsNullOrWhiteSpace(request.StudentCode)
                ? request.StudentCode.Trim().ToUpperInvariant()
                : ExtractStudentCode(request.Email);

            var isFptEmail = request.Email.EndsWith("@fpt.edu.vn", StringComparison.OrdinalIgnoreCase)
                || request.Email.EndsWith("@fe.edu.vn", StringComparison.OrdinalIgnoreCase);

            user = new User
            {
                Email = request.Email.Trim(),
                NormalizedEmail = normalizedEmail,
                PasswordHash = passwordHash,
                StudentCode = studentCode,
                AccountStatus = AccountStatusConstants.Active,
                VerificationStatus = isFptEmail ? "VERIFIED" : "UNVERIFIED",
                VerificationMethod = isFptEmail ? "UNIVERSITY_EMAIL" : "SELF_REGISTRATION",
                EmailVerifiedAt = isFptEmail ? now : null,
                VerifiedAt = isFptEmail ? now : null,
                CreatedAt = now,
                UpdatedAt = now
            };

            // Determine alumni status if student code is older cohort
            user.DetermineAlumniStatus();

            await _userRepository.AddAsync(user, cancellationToken);
            await _userRepository.SaveChangesAsync(cancellationToken);
        }

        // Assign role: Student (base university role, also automatically inherits if Alumni)
        var roleCode = user.IsAlumni() ? RoleConstants.Alumni : RoleConstants.Student;
        await _userRepository.AssignRoleAsync(user.UserId, roleCode, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        // Ensure profile & governance accounts
        await _userRepository.EnsureGovernanceAccountAsync(user.UserId, roleCode, cancellationToken);
        await _userRepository.EnsureProfileAsync(user.UserId, request.FullName.Trim(), cancellationToken);

        // Upsert Device
        var fingerprint = !string.IsNullOrWhiteSpace(request.DeviceFingerprint)
            ? request.DeviceFingerprint.Trim()
            : "browser-reg-" + (request.UserAgent?.GetHashCode() ?? 0);

        var device = new UserDevice
        {
            UserId = user.UserId,
            DeviceFingerprint = fingerprint,
            DeviceName = request.DeviceName ?? "Standard Browser (Registration)",
            DeviceType = request.DeviceType ?? "Desktop",
            OperatingSystem = request.OperatingSystem,
            Browser = request.Browser,
            IsTrusted = true,
            FirstSeenAt = now,
            LastSeenAt = now
        };
        await _deviceRepository.AddAsync(device, cancellationToken);
        await _deviceRepository.SaveChangesAsync(cancellationToken);

        // Create Session
        var (refreshToken, refreshTokenHash) = _jwtTokenGenerator.GenerateRefreshToken();
        var session = new UserSession
        {
            UserId = user.UserId,
            DeviceId = device.DeviceId,
            RefreshTokenHash = refreshTokenHash,
            RefreshTokenExpiresAt = now.AddDays(7),
            IpAddress = request.IpAddress,
            UserAgent = request.UserAgent,
            CreatedAt = now,
            LastActiveAt = now
        };
        await _sessionRepository.AddAsync(session, cancellationToken);
        await _sessionRepository.SaveChangesAsync(cancellationToken);

        // Fetch Roles & Generate Token
        var directRoles = await _userRepository.GetRolesByUserIdAsync(user.UserId, cancellationToken);
        var effectiveRoles = RoleConstants.ResolveEffectiveRoles(directRoles).ToList();

        var accessToken = _jwtTokenGenerator.GenerateAccessToken(user, effectiveRoles, session.SessionId);
        user.LastLoginAt = now;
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
                FullName = request.FullName.Trim(),
                Role = roleCode,
                Roles = effectiveRoles,
                AccountStatus = user.AccountStatus,
                EmailVerified = user.EmailVerifiedAt.HasValue,
                CreatedAt = user.CreatedAt
            }
        };
    }

    private static string? ExtractStudentCode(string email)
    {
        var match = StudentCodeRegex().Match(email);
        return match.Success ? match.Value.ToUpperInvariant() : null;
    }

    [GeneratedRegex(@"([a-zA-Z]{2}\d{6})(?=@|$)", RegexOptions.IgnoreCase)]
    private static partial Regex StudentCodeRegex();
}
