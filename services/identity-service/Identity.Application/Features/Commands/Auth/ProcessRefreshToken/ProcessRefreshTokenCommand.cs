using MediatR;
using Identity.Application.DTOs.Auth;
using Identity.Application.DTOs.Common;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.Auth.ProcessRefreshToken;

// Lệnh làm mới access token bằng refresh token hiện tại.
public record ProcessRefreshTokenCommand(
    string RefreshToken,
    string? IpAddress = null,
    string? UserAgent = null
) : IRequest<LoginResponseDto>;

// Handler xác thực refresh token, xoay vòng (rotate) refresh token mới và cấp JWT access token cho Staff hoặc User.
public sealed class ProcessRefreshTokenCommandHandler
    : IRequestHandler<ProcessRefreshTokenCommand, LoginResponseDto>
{
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IUserRepository _userRepository;
    private readonly IStaffRepository _staffRepository;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public ProcessRefreshTokenCommandHandler(
        IUserSessionRepository sessionRepository,
        IUserRepository userRepository,
        IStaffRepository staffRepository,
        IJwtTokenGenerator jwtTokenGenerator)
    {
        _sessionRepository = sessionRepository;
        _userRepository = userRepository;
        _staffRepository = staffRepository;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<LoginResponseDto> Handle(
        ProcessRefreshTokenCommand request,
        CancellationToken cancellationToken)
    {
        // Bước 1: Kiểm tra refresh token đầu vào, tìm phiên và xác minh phiên chưa bị thu hồi/hết hạn
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new IdentityValidationException(nameof(request.RefreshToken), "Refresh token cannot be empty.");
        }

        var tokenHash = _jwtTokenGenerator.HashToken(request.RefreshToken.Trim());
        var session = await _sessionRepository.GetByRefreshTokenHashAsync(tokenHash, cancellationToken);

        if (session == null || session.RevokedAt != null)
        {
            throw new UnauthorizedException("Invalid or revoked refresh token.");
        }

        if (session.RefreshTokenExpiresAt <= DateTime.UtcNow)
        {
            throw new UnauthorizedException("Refresh token has expired. Please log in again.");
        }

        // Bước 2: Xử lý làm mới phiên của Nhân sự (Staff)
        if (session.StaffId.HasValue)
        {
            var staff = await _staffRepository.GetByIdAsync(session.StaffId.Value, cancellationToken);
            if (staff == null || staff.DeletedAt != null || staff.AccountStatus != "ACTIVE")
            {
                session.Revoke("Account is not active or has been deleted.");
                await _sessionRepository.SaveChangesAsync(cancellationToken);
                throw new UnauthorizedException("Staff account is suspended or deleted.");
            }

            var roleCode = await _staffRepository.GetRoleCodeByStaffIdAsync(staff.StaffId, cancellationToken) ?? RoleConstants.Admin;
            var effectiveRoles = RoleConstants.ResolveEffectiveRoles(new[] { roleCode });

            // Xoay vòng refresh token mới và gia hạn phiên 7 ngày
            var (newRefreshToken, newRefreshTokenHash) = _jwtTokenGenerator.GenerateRefreshToken();
            session.RefreshTokenHash = newRefreshTokenHash;
            session.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7);
            session.LastActiveAt = DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(request.IpAddress)) session.IpAddress = request.IpAddress;
            if (!string.IsNullOrWhiteSpace(request.UserAgent)) session.UserAgent = request.UserAgent;

            await _sessionRepository.SaveChangesAsync(cancellationToken);

            var accessToken = _jwtTokenGenerator.GenerateAccessTokenForStaff(staff, effectiveRoles, session.SessionId);

            return new LoginResponseDto
            {
                RequiresTwoFactor = false,
                AccessToken = accessToken,
                RefreshToken = newRefreshToken,
                ExpiresInSeconds = _jwtTokenGenerator.AccessTokenExpirationSeconds,
                SessionId = session.SessionId,
                User = new UserInfoDto
                {
                    UserId = staff.StaffId,
                    Email = staff.Email,
                    FullName = staff.StaffCode,
                    Role = roleCode,
                    Roles = effectiveRoles.ToList(),
                    AvatarUrl = null,
                    VerificationStatus = staff.VerificationStatus,
                    AccountStatus = staff.AccountStatus,
                    IsStaff = true,
                    CreatedAt = staff.CreatedAt
                }
            };
        }

        // Bước 3: Xử lý làm mới phiên của Người dùng (User)
        if (session.UserId.HasValue)
        {
            var user = await _userRepository.GetByIdAsync(session.UserId.Value, cancellationToken);
            if (user == null || user.DeletedAt != null || !string.Equals(user.AccountStatus, AccountStatusConstants.Active, StringComparison.OrdinalIgnoreCase))
            {
                session.Revoke("Account is not active or has been deleted.");
                await _sessionRepository.SaveChangesAsync(cancellationToken);
                throw new UnauthorizedException("User account is not active or has been deleted.");
            }

            var directRoles = await _userRepository.GetRolesByUserIdAsync(user.UserId, cancellationToken);
            var effectiveRoles = RoleConstants.ResolveEffectiveRoles(directRoles);

            // Xoay vòng refresh token mới và gia hạn phiên 7 ngày
            var (newRefreshToken, newRefreshTokenHash) = _jwtTokenGenerator.GenerateRefreshToken();
            session.RefreshTokenHash = newRefreshTokenHash;
            session.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7);
            session.LastActiveAt = DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(request.IpAddress)) session.IpAddress = request.IpAddress;
            if (!string.IsNullOrWhiteSpace(request.UserAgent)) session.UserAgent = request.UserAgent;

            await _sessionRepository.SaveChangesAsync(cancellationToken);

            var accessToken = _jwtTokenGenerator.GenerateAccessToken(user, effectiveRoles, session.SessionId);

            var primaryRole = directRoles.FirstOrDefault() ?? RoleConstants.Student;

            return new LoginResponseDto
            {
                RequiresTwoFactor = false,
                AccessToken = accessToken,
                RefreshToken = newRefreshToken,
                ExpiresInSeconds = _jwtTokenGenerator.AccessTokenExpirationSeconds,
                SessionId = session.SessionId,
                User = new UserInfoDto
                {
                    UserId = user.UserId,
                    Email = user.Email,
                    StudentCode = user.StudentCode,
                    FullName = user.Email.Split('@')[0],
                    Role = primaryRole,
                    Roles = effectiveRoles.ToList(),
                    AvatarUrl = null,
                    VerificationStatus = user.VerificationStatus,
                    AcademicStatus = user.AcademicStatus,
                    IsExternal = user.IsExternal(),
                    AccountStatus = user.AccountStatus,
                    IsStaff = false,
                    CreatedAt = user.CreatedAt
                }
            };
        }

        throw new UnauthorizedException("Invalid session state.");
    }
}
