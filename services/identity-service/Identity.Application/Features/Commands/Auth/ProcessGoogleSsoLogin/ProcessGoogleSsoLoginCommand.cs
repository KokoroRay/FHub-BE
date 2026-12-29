using System.Text.RegularExpressions;
using MediatR;
using Identity.Application.DTOs.Auth;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;
using Identity.Application.Validators;

namespace Identity.Application.Features.Commands.Auth.ProcessGoogleSsoLogin;

// Lệnh đăng nhập bằng Google SSO kèm thông tin thiết bị và phiên kết nối.
public sealed record ProcessGoogleSsoLoginCommand(
    string IdToken,
    string? DeviceFingerprint = null,
    string? DeviceName = null,
    string? DeviceType = null,
    string? OperatingSystem = null,
    string? Browser = null,
    string? IpAddress = null,
    string? UserAgent = null
) : IRequest<LoginResponseDto>;

// Handler xử lý xác thực Google ID token, liên kết hoặc tự tạo tài khoản FPT, cấp phiên và JWT.
public sealed partial class ProcessGoogleSsoLoginCommandHandler : IRequestHandler<ProcessGoogleSsoLoginCommand, LoginResponseDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IUserDeviceRepository _deviceRepository;
    private readonly IExternalLoginRepository _externalLoginRepository;
    private readonly ILoginAttemptRepository _loginAttemptRepository;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IGoogleTokenValidator _googleTokenValidator;

    public ProcessGoogleSsoLoginCommandHandler(
        IUserRepository userRepository,
        IUserSessionRepository sessionRepository,
        IUserDeviceRepository deviceRepository,
        IExternalLoginRepository externalLoginRepository,
        ILoginAttemptRepository loginAttemptRepository,
        IJwtTokenGenerator jwtTokenGenerator,
        IGoogleTokenValidator googleTokenValidator)
    {
        _userRepository = userRepository;
        _sessionRepository = sessionRepository;
        _deviceRepository = deviceRepository;
        _externalLoginRepository = externalLoginRepository;
        _loginAttemptRepository = loginAttemptRepository;
        _jwtTokenGenerator = jwtTokenGenerator;
        _googleTokenValidator = googleTokenValidator;
    }

    public async Task<LoginResponseDto> Handle(ProcessGoogleSsoLoginCommand request, CancellationToken cancellationToken)
    {
        // Bước 1: Xác thực Google ID token và kiểm tra email đã xác minh thuộc hệ thống FPT
        var googleUser = await _googleTokenValidator.ValidateAsync(request.IdToken, cancellationToken);

        if (!googleUser.EmailVerified)
        {
            await RecordAttemptAsync(null, googleUser.Email, false, "GOOGLE_EMAIL_NOT_VERIFIED", request, cancellationToken);
            throw new UnauthorizedException("Google account email is not verified.");
        }

        var isSchoolEmail = RegisterUserValidator.IsValidFptEmail(googleUser.Email);

        // Bước 2: Tìm tài khoản đã liên kết Google, liên kết email có sẵn hoặc tự động tạo tài khoản mới
        var normalizedEmail = googleUser.Email.Trim().ToUpperInvariant();
        var externalLogin = await _externalLoginRepository.GetByProviderAndProviderUserIdAsync("GOOGLE", googleUser.Subject, cancellationToken);

        User user;

        if (externalLogin != null)
        {
            if (!externalLogin.UserId.HasValue)
            {
                await RecordAttemptAsync(null, googleUser.Email, false, "EXTERNAL_LOGIN_NOT_USER", request, cancellationToken);
                throw new UnauthorizedException("Google login is not associated with a user account.");
            }

            var existingUser = await _userRepository.GetByIdAsync(externalLogin.UserId.Value, cancellationToken);
            if (existingUser == null || existingUser.DeletedAt != null)
            {
                await RecordAttemptAsync(null, googleUser.Email, false, "LINKED_USER_NOT_FOUND", request, cancellationToken);
                throw new UnauthorizedException("User account associated with this Google login no longer exists.");
            }

            if (!existingUser.IsActive())
            {
                await RecordAttemptAsync(existingUser.UserId, googleUser.Email, false, $"ACCOUNT_{existingUser.AccountStatus}", request, cancellationToken);
                throw new ForbiddenException($"Account status is {existingUser.AccountStatus}. Please contact support.");
            }

            if (existingUser.IsLockedOut())
            {
                await RecordAttemptAsync(existingUser.UserId, googleUser.Email, false, "ACCOUNT_LOCKED", request, cancellationToken);
                throw new AccountLockedException(existingUser.LockedUntil);
            }

            externalLogin.LastLoginAt = DateTime.UtcNow;
            user = existingUser;
        }
        else
        {
            // Kiểm tra tài khoản đã tồn tại theo email hay chưa
            var existingUser = await _userRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);
            if (existingUser != null)
            {
                if (existingUser.DeletedAt != null || !existingUser.IsActive())
                {
                    await RecordAttemptAsync(existingUser.UserId, googleUser.Email, false, $"ACCOUNT_{existingUser.AccountStatus}", request, cancellationToken);
                    throw new ForbiddenException($"Account status is {existingUser.AccountStatus}. Please contact support.");
                }

                // Bổ sung mã sinh viên từ email Google nếu tài khoản cũ chưa có
                if (string.IsNullOrWhiteSpace(existingUser.StudentCode))
                {
                    var extracted = ExtractStudentCode(googleUser.Email);
                    if (!string.IsNullOrWhiteSpace(extracted))
                    {
                        existingUser.StudentCode = extracted;
                        existingUser.DetermineAlumniStatus();
                    }
                }

                // Đảm bảo email này chưa bị liên kết với một tài khoản Google khác
                var existingGoogle = await _externalLoginRepository.GetByUserIdAndProviderAsync(existingUser.UserId, "GOOGLE", cancellationToken);
                if (existingGoogle != null && existingGoogle.ProviderUserId != googleUser.Subject)
                {
                    await RecordAttemptAsync(existingUser.UserId, googleUser.Email, false, "EXTERNAL_ACCOUNT_CONFLICT", request, cancellationToken);
                    throw new ConflictException("This email address is already linked with another Google account.");
                }

                if (existingGoogle == null)
                {
                    var newExtLogin = new ExternalLogin
                    {
                        UserId = existingUser.UserId,
                        Provider = "GOOGLE",
                        ProviderUserId = googleUser.Subject,
                        ProviderEmail = googleUser.Email,
                        LinkedAt = DateTime.UtcNow,
                        LastLoginAt = DateTime.UtcNow
                    };
                    await _externalLoginRepository.AddAsync(newExtLogin, cancellationToken);
                }

                if (!existingUser.EmailVerifiedAt.HasValue)
                {
                    existingUser.EmailVerifiedAt = DateTime.UtcNow;
                    existingUser.VerificationStatus = "VERIFIED";
                    existingUser.VerificationMethod = "GOOGLE_SSO";
                    existingUser.VerifiedAt = DateTime.UtcNow;
                }

                user = existingUser;
                var existingRoleCode = existingUser.IsAlumni() ? RoleConstants.Alumni : RoleConstants.Student;
                await _userRepository.EnsureGovernanceAccountAsync(existingUser.UserId, existingRoleCode, cancellationToken);
                await _userRepository.EnsureProfileAsync(existingUser.UserId, (googleUser.Name ?? existingUser.Email.Split('@')[0]).Trim(), cancellationToken);
            }
            else
            {
                // Tự động khởi tạo tài khoản mới (Sinh viên FPT / Cựu sinh viên / Người dùng ngoài hệ thống)
                var studentCode = isSchoolEmail ? ExtractStudentCode(googleUser.Email) : null;

                user = new User
                {
                    Email = googleUser.Email,
                    NormalizedEmail = normalizedEmail,
                    PasswordHash = string.Empty, // Chưa thiết lập mật khẩu đăng nhập trực tiếp
                    StudentCode = studentCode,
                    AcademicStatus = isSchoolEmail ? "STUDYING" : "EXTERNAL",
                    EmailVerifiedAt = DateTime.UtcNow,
                    VerificationStatus = isSchoolEmail ? "VERIFIED" : "UNVERIFIED",
                    VerificationMethod = isSchoolEmail ? "GOOGLE_SSO" : "GOOGLE_SSO_EXTERNAL",
                    VerifiedAt = isSchoolEmail ? DateTime.UtcNow : null,
                    TwoFactorEnabled = false,
                    AccountStatus = AccountStatusConstants.Active,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                user.DetermineAlumniStatus();

                await _userRepository.AddAsync(user, cancellationToken);
                await _userRepository.SaveChangesAsync(cancellationToken);

                // Gán vai trò mặc định Student hoặc Alumni và khởi tạo hồ sơ liên quan
                var roleCode = user.IsAlumni() ? RoleConstants.Alumni : RoleConstants.Student;
                if (!user.IsExternal())
                {
                    await _userRepository.AssignRoleAsync(user.UserId, roleCode, cancellationToken);
                    await _userRepository.SaveChangesAsync(cancellationToken);
                }

                await _userRepository.EnsureGovernanceAccountAsync(user.UserId, roleCode, cancellationToken);
                await _userRepository.EnsureProfileAsync(user.UserId, (googleUser.Name ?? user.Email.Split('@')[0]).Trim(), cancellationToken);

                var newExtLogin = new ExternalLogin
                {
                    UserId = user.UserId,
                    Provider = "GOOGLE",
                    ProviderUserId = googleUser.Subject,
                    ProviderEmail = googleUser.Email,
                    LinkedAt = DateTime.UtcNow,
                    LastLoginAt = DateTime.UtcNow
                };
                await _externalLoginRepository.AddAsync(newExtLogin, cancellationToken);
            }
        }

        // Bước 3: Thêm mới hoặc cập nhật thông tin thiết bị đăng nhập
        var fingerprint = !string.IsNullOrWhiteSpace(request.DeviceFingerprint)
            ? request.DeviceFingerprint.Trim()
            : "browser-google-" + (request.UserAgent?.GetHashCode() ?? 0);

        var device = await _deviceRepository.GetByUserAndFingerprintAsync(user.UserId, fingerprint, cancellationToken);
        if (device == null)
        {
            device = new UserDevice
            {
                UserId = user.UserId,
                DeviceFingerprint = fingerprint,
                DeviceName = request.DeviceName ?? "Standard Browser (Google SSO)",
                DeviceType = request.DeviceType ?? "Desktop",
                OperatingSystem = request.OperatingSystem,
                Browser = request.Browser,
                IsTrusted = true, // Thiết bị đã xác thực qua Google SSO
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

        // Bước 4: Tạo phiên đăng nhập mới và sinh refresh token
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

        // Bước 5: Lấy vai trò hiệu lực, sinh JWT access token và ghi nhật ký đăng nhập thành công
        var directRoles = await _userRepository.GetRolesByUserIdAsync(user.UserId, cancellationToken);
        var effectiveRoles = RoleConstants.ResolveEffectiveRoles(directRoles).ToList();

        var accessToken = _jwtTokenGenerator.GenerateAccessToken(user, effectiveRoles, session.SessionId);
        user.LastLoginAt = DateTime.UtcNow;

        await RecordAttemptAsync(user.UserId, googleUser.Email, true, null, request, cancellationToken);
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
                FullName = googleUser.Name ?? user.Email.Split('@')[0],
                Roles = effectiveRoles,
                AccountStatus = user.AccountStatus,
                EmailVerified = true,
                VerificationStatus = user.VerificationStatus,
                AcademicStatus = user.AcademicStatus,
                IsExternal = user.IsExternal()
            }
        };
    }

    // Trích xuất mã sinh viên FPT từ địa chỉ email (ví dụ: HE163421, SE170001).
    private static string? ExtractStudentCode(string email)
    {
        var match = StudentCodeRegex().Match(email);
        return match.Success ? match.Value.ToUpperInvariant() : null;
    }

    [GeneratedRegex(@"([a-zA-Z]{2}\d{6})(?=@|$)", RegexOptions.IgnoreCase)]
    private static partial Regex StudentCodeRegex();

    // Ghi nhận lịch sử một lần thử đăng nhập Google SSO.
    private async Task RecordAttemptAsync(
        long? userId,
        string identifier,
        bool success,
        string? failureReason,
        ProcessGoogleSsoLoginCommand request,
        CancellationToken cancellationToken)
    {
        var attempt = new LoginAttempt
        {
            UserId = userId,
            AttemptedIdentifier = identifier,
            LoginMethod = LoginMethods.GoogleSso,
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
