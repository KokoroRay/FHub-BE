using MediatR;
using Identity.Application.DTOs.Common;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.ResetPassword;

public sealed record ResetPasswordCommand(
    string Email,
    string ResetToken,
    string NewPassword,
    string ConfirmPassword
) : IRequest<ApiResponse>;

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

        // 1. Check Staff first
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

                if (!string.IsNullOrEmpty(staff.PasswordHash) && _passwordHasher.VerifyPassword(request.NewPassword, staff.PasswordHash))
                {
                    throw new IdentityValidationException("NewPassword", "New password cannot be the same as your current password.");
                }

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

        // 2. Fallback to User
        var user = await _userRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);

        if (user == null || user.DeletedAt != null)
        {
            throw new NotFoundException("User", request.Email);
        }

        if (!user.IsActive())
        {
            throw new ForbiddenException($"Account status is {user.AccountStatus}. Please contact support.");
        }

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

        // Prevent password reuse
        if (!string.IsNullOrEmpty(user.PasswordHash) && _passwordHasher.VerifyPassword(request.NewPassword, user.PasswordHash))
        {
            throw new IdentityValidationException("NewPassword", "New password cannot be the same as your current password.");
        }

        // Update password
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

        // Revoke all active sessions upon password reset (enterprise security requirement)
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
