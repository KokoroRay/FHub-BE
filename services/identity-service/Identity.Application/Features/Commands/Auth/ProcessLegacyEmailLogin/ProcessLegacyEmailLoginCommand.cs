using MediatR;
using Identity.Application.DTOs.Auth;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.Auth.ProcessLegacyEmailLogin;

// Lệnh đăng nhập bằng email và mật khẩu (hỗ trợ cả Staff và User).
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

// Handler xử lý đăng nhập bằng email/mật khẩu, kiểm tra khóa tài khoản, 2FA, quản lý thiết bị và cấp token.
public sealed class ProcessLegacyEmailLoginCommandHandler : IRequestHandler<ProcessLegacyEmailLoginCommand, LoginResponseDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IStaffRepository? _staffRepository;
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
        IEmailService emailService,
        IStaffRepository? staffRepository = null)
    {
        _userRepository = userRepository;
        _staffRepository = staffRepository;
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

        // Bước 1: Ưu tiên tìm tài khoản Nhân sự trước (Admin, Mod, SchoolRep)
        if (_staffRepository != null)
        {
            var staff = await _staffRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);
            if (staff != null)
            {
                return await HandleStaffLoginAsync(staff, request, cancellationToken);
            }
        }

        // Bước 2: Tìm trong bảng Người dùng (Student, Alumni)
        var user = await _userRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        if (user != null)
        {
            return await HandleUserLoginAsync(user, request, cancellationToken);
        }

        // Bước 3: Không tìm thấy tài khoản ở cả hai bảng
        await RecordAttemptAsync(null, null, request.Email, false, "USER_NOT_FOUND", request, cancellationToken);
        throw new UnauthorizedException("Invalid email or password.");
    }

    // Xử lý quy trình đăng nhập riêng cho tài khoản nhân sự (Staff).
    private async Task<LoginResponseDto> HandleStaffLoginAsync(
        Identity.Domain.Entities.Staff staff,
        ProcessLegacyEmailLoginCommand request,
        CancellationToken cancellationToken)
    {
        // Kiểm tra trạng thái xóa, khóa tạm thời và hoạt động của tài khoản nhân sự
        if (staff.DeletedAt != null)
        {
            await RecordAttemptAsync(null, staff.StaffId, request.Email, false, "STAFF_DELETED", request, cancellationToken);
            throw new UnauthorizedException("Invalid email or password.");
        }

        if (staff.IsLockedOut())
        {
            await RecordAttemptAsync(null, staff.StaffId, request.Email, false, "ACCOUNT_LOCKED", request, cancellationToken);
            throw new AccountLockedException(staff.LockedUntil, $"Account is locked until {staff.LockedUntil:yyyy-MM-dd HH:mm:ss} UTC due to multiple failed login attempts.");
        }

        if (staff.LockedUntil.HasValue && staff.LockedUntil.Value <= DateTime.UtcNow)
        {
            staff.ResetFailedLogin();
        }

        if (!staff.IsActive())
        {
            await RecordAttemptAsync(null, staff.StaffId, request.Email, false, $"ACCOUNT_{staff.AccountStatus}", request, cancellationToken);
            throw new ForbiddenException($"Account status is {staff.AccountStatus}. Please contact support.");
        }

        // Kiểm tra mật khẩu và ghi nhận số lần nhập sai (khóa 15 phút sau 5 lần sai liên tiếp)
        if (string.IsNullOrEmpty(staff.PasswordHash))
        {
            await RecordAttemptAsync(null, staff.StaffId, request.Email, false, "NO_PASSWORD_SET", request, cancellationToken);
            throw new UnauthorizedException("Tài khoản nhân viên này chưa thiết lập mật khẩu đăng nhập trực tiếp. Vui lòng liên hệ quản trị viên hoặc dùng tính năng 'Quên mật khẩu'.");
        }

        if (!_passwordHasher.VerifyPassword(request.Password, staff.PasswordHash))
        {
            staff.RecordFailedLogin(maxFailedAttempts: 5, lockoutMinutes: 15);
            await RecordAttemptAsync(null, staff.StaffId, request.Email, false, "INVALID_PASSWORD", request, cancellationToken);
            await _staffRepository!.SaveChangesAsync(cancellationToken);

            if (staff.IsLockedOut())
            {
                throw new AccountLockedException(staff.LockedUntil, $"Account has been locked until {staff.LockedUntil:yyyy-MM-dd HH:mm:ss} UTC due to 5 consecutive failed login attempts.");
            }

            throw new UnauthorizedException("Invalid email or password.");
        }

        staff.ResetFailedLogin();

        // Lấy vai trò trực tiếp và suy diễn vai trò hiệu lực
        var roleCode = staff.Role?.RoleCode
            ?? await _staffRepository!.GetRoleCodeByStaffIdAsync(staff.StaffId, cancellationToken)
            ?? RoleConstants.Staff;

        var directRoles = new List<string> { roleCode };
        var effectiveRoles = RoleConstants.ResolveEffectiveRoles(directRoles).ToList();

        var userInfo = new UserInfoDto
        {
            UserId = staff.StaffId,
            Email = staff.Email,
            StudentCode = staff.StaffCode,
            Roles = effectiveRoles,
            AccountStatus = staff.AccountStatus,
            EmailVerified = staff.EmailVerifiedAt.HasValue
        };

        // Nếu bật 2FA, tạo challenge token (và gửi OTP qua email nếu dùng EmailOtp)
        if (staff.TwoFactorEnabled)
        {
            var (plainToken, tokenHash) = _twoFactorService.GenerateChallengeToken();

            var challengeToken = new AuthToken
            {
                StaffId = staff.StaffId,
                TokenType = AuthTokenTypes.TwoFactorChallenge,
                TokenHash = tokenHash,
                ExpiresAt = DateTime.UtcNow.AddMinutes(5),
                AttemptCount = 0,
                RequestedIpAddress = request.IpAddress,
                CreatedAt = DateTime.UtcNow
            };

            await _tokenRepository.AddAsync(challengeToken, cancellationToken);

            var method = string.IsNullOrWhiteSpace(staff.TwoFactorMethod) ? TwoFactorMethods.Totp : staff.TwoFactorMethod;
            if (method.Equals(TwoFactorMethods.EmailOtp, StringComparison.OrdinalIgnoreCase))
            {
                var otp = _twoFactorService.GenerateEmailOtp();
                staff.TwoFactorSecretEncrypted = _passwordHasher.HashPassword(otp);
                await _emailService.SendTwoFactorOtpEmailAsync(staff.Email, otp, cancellationToken);
            }

            await RecordAttemptAsync(null, staff.StaffId, request.Email, true, "2FA_CHALLENGE_REQUIRED", request, cancellationToken);
            await _staffRepository!.SaveChangesAsync(cancellationToken);

            return new LoginResponseDto
            {
                RequiresTwoFactor = true,
                TwoFactorToken = plainToken,
                TwoFactorMethod = method,
                User = userInfo
            };
        }

        // Thêm mới hoặc cập nhật thiết bị, tạo phiên và cấp cặp JWT/RefreshToken
        var fingerprint = !string.IsNullOrWhiteSpace(request.DeviceFingerprint)
            ? request.DeviceFingerprint.Trim()
            : "browser-default-" + (request.UserAgent?.GetHashCode() ?? 0);

        var device = await _deviceRepository.GetByStaffAndFingerprintAsync(staff.StaffId, fingerprint, cancellationToken);
        if (device == null)
        {
            device = new UserDevice
            {
                StaffId = staff.StaffId,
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
            StaffId = staff.StaffId,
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

        var accessToken = _jwtTokenGenerator.GenerateAccessTokenForStaff(staff, effectiveRoles, session.SessionId);
        staff.LastLoginAt = DateTime.UtcNow;

        await RecordAttemptAsync(null, staff.StaffId, request.Email, true, null, request, cancellationToken);
        await _staffRepository!.SaveChangesAsync(cancellationToken);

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

    // Xử lý quy trình đăng nhập cho tài khoản người dùng (Student/Alumni).
    private async Task<LoginResponseDto> HandleUserLoginAsync(
        User user,
        ProcessLegacyEmailLoginCommand request,
        CancellationToken cancellationToken)
    {
        // Kiểm tra trạng thái xóa, khóa tạm thời và hoạt động của tài khoản người dùng
        if (user.DeletedAt != null)
        {
            await RecordAttemptAsync(user.UserId, null, request.Email, false, "USER_NOT_FOUND", request, cancellationToken);
            throw new UnauthorizedException("Invalid email or password.");
        }

        if (user.IsLockedOut())
        {
            await RecordAttemptAsync(user.UserId, null, request.Email, false, "ACCOUNT_LOCKED", request, cancellationToken);
            throw new AccountLockedException(user.LockedUntil, $"Account is locked until {user.LockedUntil:yyyy-MM-dd HH:mm:ss} UTC due to multiple failed login attempts.");
        }

        if (user.LockedUntil.HasValue && user.LockedUntil.Value <= DateTime.UtcNow)
        {
            user.ResetFailedLogin();
        }

        if (!user.IsActive())
        {
            await RecordAttemptAsync(user.UserId, null, request.Email, false, $"ACCOUNT_{user.AccountStatus}", request, cancellationToken);
            throw new ForbiddenException($"Account status is {user.AccountStatus}. Please contact support.");
        }

        // Kiểm tra mật khẩu (chặn nếu tài khoản Google SSO chưa đặt mật khẩu) và xử lý khóa khi nhập sai 5 lần
        if (string.IsNullOrEmpty(user.PasswordHash))
        {
            await RecordAttemptAsync(user.UserId, null, request.Email, false, "NO_PASSWORD_SET_SSO_USER", request, cancellationToken);
            throw new UnauthorizedException("Tài khoản này được đăng ký qua Google SSO và chưa thiết lập mật khẩu. Vui lòng đăng nhập bằng Google hoặc bấm 'Quên mật khẩu' để tạo mật khẩu đăng nhập.");
        }

        if (!_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            user.RecordFailedLogin(maxFailedAttempts: 5, lockoutMinutes: 15);
            await RecordAttemptAsync(user.UserId, null, request.Email, false, "INVALID_PASSWORD", request, cancellationToken);
            await _userRepository.SaveChangesAsync(cancellationToken);

            if (user.IsLockedOut())
            {
                throw new AccountLockedException(user.LockedUntil, $"Account has been locked until {user.LockedUntil:yyyy-MM-dd HH:mm:ss} UTC due to 5 consecutive failed login attempts.");
            }

            throw new UnauthorizedException("Invalid email or password.");
        }

        user.ResetFailedLogin();
        user.DetermineAlumniStatus();

        // Lấy vai trò trực tiếp và vai trò hiệu lực
        var directRoles = await _userRepository.GetRolesByUserIdAsync(user.UserId, cancellationToken);
        var effectiveRoles = RoleConstants.ResolveEffectiveRoles(directRoles).ToList();

        var userInfo = new UserInfoDto
        {
            UserId = user.UserId,
            Email = user.Email,
            StudentCode = user.StudentCode,
            Roles = effectiveRoles,
            AccountStatus = user.AccountStatus,
            EmailVerified = user.EmailVerifiedAt.HasValue,
            VerificationStatus = user.VerificationStatus,
            AcademicStatus = user.AcademicStatus,
            IsExternal = user.IsExternal()
        };

        // Nếu bật 2FA, sinh challenge token và gửi mã OTP nếu cấu hình EmailOtp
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

            await RecordAttemptAsync(user.UserId, null, request.Email, true, "2FA_CHALLENGE_REQUIRED", request, cancellationToken);
            await _userRepository.SaveChangesAsync(cancellationToken);

            return new LoginResponseDto
            {
                RequiresTwoFactor = true,
                TwoFactorToken = plainToken,
                TwoFactorMethod = method,
                User = userInfo
            };
        }

        // Thêm mới hoặc cập nhật thiết bị, tạo phiên và cấp cặp JWT/RefreshToken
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

        await RecordAttemptAsync(user.UserId, null, request.Email, true, null, request, cancellationToken);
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

    // Ghi nhận lịch sử một lần thử đăng nhập bằng email.
    private async Task RecordAttemptAsync(
        long? userId,
        long? staffId,
        string identifier,
        bool success,
        string? failureReason,
        ProcessLegacyEmailLoginCommand request,
        CancellationToken cancellationToken)
    {
        var attempt = new LoginAttempt
        {
            UserId = userId,
            StaffId = staffId,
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
