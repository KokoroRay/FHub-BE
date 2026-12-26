using MediatR;
using Identity.Application.DTOs.Common;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.Auth.ResetPassword;

// Lệnh đặt lại mật khẩu mới bằng mã reset token (hỗ trợ cả Staff và User).
public sealed record ResetPasswordCommand(
    string Email,
    string ResetToken,
    string NewPassword,
    string ConfirmPassword
) : IRequest<ApiResponse>;

// Handler xác minh reset token, cập nhật mật khẩu mới, tăng TokenVersion và thu hồi toàn bộ phiên đang hoạt động.
public sealed class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand, ApiResponse>
{
    private readonly IUserRepository _userRepository;
    private readonly IStaffRepository? _staffRepository;
    private readonly IAuthTokenRepository _tokenRepository;
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public ResetPasswordCommandHandler(
        IUserRepository userRepository,
        IAuthTokenRepository tokenRepository,
        IUserSessionRepository sessionRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IStaffRepository? staffRepository = null)
    {
        _userRepository = userRepository;
        _staffRepository = staffRepository;
        _tokenRepository = tokenRepository;
        _sessionRepository = sessionRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<ApiResponse> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();

        // Bước 1: Kiểm tra và đặt lại mật khẩu cho Nhân sự (Staff) nếu khớp email
        if (_staffRepository != null)
        {
            var staff = await _staffRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);
            if (staff != null)
            {
                if (staff.DeletedAt != null)
                {
                    throw new NotFoundException("Staff", request.Email);
                }

                if (!staff.IsActive())
                {
                    throw new ForbiddenException($"Account status is {staff.AccountStatus}. Please contact support.");
                }

                // Kiểm tra tính hợp lệ và giới hạn số lần thử của mã reset token
                var staffTokenHash = _jwtTokenGenerator.HashToken(request.ResetToken.Trim());
                var staffToken = await _tokenRepository.GetByTokenHashAsync(staffTokenHash, AuthTokenTypes.PasswordReset, cancellationToken);

                if (staffToken == null || !staffToken.IsValid() || staffToken.StaffId != staff.StaffId)
                {
                    throw new UnauthorizedException("Invalid or expired password reset token.");
                }

                if (staffToken.AttemptCount >= 5)
                {
                    staffToken.Revoke();
                    await _tokenRepository.SaveChangesAsync(cancellationToken);
                    throw new UnauthorizedException("Maximum verification attempts exceeded. Reset token revoked. Please request a new one.");
                }

                // Không cho phép đặt lại trùng với mật khẩu hiện tại
                if (!string.IsNullOrEmpty(staff.PasswordHash) && _passwordHasher.VerifyPassword(request.NewPassword, staff.PasswordHash))
                {
                    throw new IdentityValidationException("NewPassword", "New password cannot be the same as your current password.");
                }

                // Cập nhật mật khẩu mới, mở khóa đăng nhập sai, đánh dấu token đã dùng và thu hồi mọi phiên đang hoạt động
                staff.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
                staff.PasswordChangedAt = DateTime.UtcNow;
                staff.ResetFailedLogin();
                staff.TokenVersion++;

                if (!staff.EmailVerifiedAt.HasValue)
                {
                    staff.EmailVerifiedAt = DateTime.UtcNow;
                    staff.VerificationStatus = "VERIFIED";
                    staff.VerifiedAt = DateTime.UtcNow;
                }

                staffToken.MarkUsed();

                var activeStaffSessions = await _sessionRepository.GetActiveSessionsByStaffIdAsync(staff.StaffId, cancellationToken);
                foreach (var s in activeStaffSessions)
                {
                    s.Revoke(RevokeReasons.PasswordReset);
                }

                await _tokenRepository.SaveChangesAsync(cancellationToken);
                await _sessionRepository.SaveChangesAsync(cancellationToken);
                await _staffRepository.SaveChangesAsync(cancellationToken);

                return ApiResponse.Ok("Password has been reset successfully. Please log in with your new password.");
            }
        }

        // Bước 2: Tìm tài khoản Người dùng (User) và xác minh trạng thái hoạt động
        var user = await _userRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);

        if (user == null || user.DeletedAt != null)
        {
            throw new NotFoundException("User", request.Email);
        }

        if (!user.IsActive())
        {
            throw new ForbiddenException($"Account status is {user.AccountStatus}. Please contact support.");
        }

        // Kiểm tra tính hợp lệ và giới hạn số lần thử của mã reset token
        var tokenHash = _jwtTokenGenerator.HashToken(request.ResetToken.Trim());
        var token = await _tokenRepository.GetByTokenHashAsync(tokenHash, AuthTokenTypes.PasswordReset, cancellationToken);

        if (token == null || !token.IsValid() || token.UserId != user.UserId)
        {
            throw new UnauthorizedException("Invalid or expired password reset token.");
        }

        if (token.AttemptCount >= 5)
        {
            token.Revoke();
            await _tokenRepository.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("Maximum verification attempts exceeded. Reset token revoked. Please request a new one.");
        }

        // Chặn tái sử dụng lại đúng mật khẩu hiện tại
        if (!string.IsNullOrEmpty(user.PasswordHash) && _passwordHasher.VerifyPassword(request.NewPassword, user.PasswordHash))
        {
            throw new IdentityValidationException("NewPassword", "New password cannot be the same as your current password.");
        }

        // Bước 3: Cập nhật mật khẩu mới, tăng TokenVersion và đánh dấu token đã sử dụng
        user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        user.PasswordChangedAt = DateTime.UtcNow;
        user.ResetFailedLogin();
        user.TokenVersion++;

        if (!user.EmailVerifiedAt.HasValue)
        {
            user.EmailVerifiedAt = DateTime.UtcNow;
            user.VerificationStatus = "VERIFIED";
            user.VerifiedAt = DateTime.UtcNow;
        }

        token.MarkUsed();

        // Thu hồi toàn bộ phiên đăng nhập đang hoạt động sau khi đặt lại mật khẩu
        var activeSessions = await _sessionRepository.GetActiveSessionsByUserIdAsync(user.UserId, cancellationToken);
        foreach (var session in activeSessions)
        {
            session.Revoke(RevokeReasons.PasswordReset);
        }

        await _tokenRepository.SaveChangesAsync(cancellationToken);
        await _sessionRepository.SaveChangesAsync(cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return ApiResponse.Ok("Password has been reset successfully. Please log in with your new password.");
    }
}
