using MediatR;
using Identity.Application.DTOs.Auth;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;

namespace Identity.Application.Features.Commands.RequestPasswordRecovery;

public sealed record RequestPasswordRecoveryCommand(
    string Email,
    string? IpAddress = null
) : IRequest<PasswordRecoveryResponseDto>;

public sealed class RequestPasswordRecoveryCommandHandler : IRequestHandler<RequestPasswordRecoveryCommand, PasswordRecoveryResponseDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IStaffRepository? _staffRepository;
    private readonly IAuthTokenRepository _tokenRepository;
    private readonly ITwoFactorService _twoFactorService;
    private readonly IEmailService _emailService;

    public RequestPasswordRecoveryCommandHandler(
        IUserRepository userRepository,
        IAuthTokenRepository tokenRepository,
        ITwoFactorService twoFactorService,
        IEmailService emailService,
        IStaffRepository? staffRepository = null)
    {
        _userRepository = userRepository;
        _staffRepository = staffRepository;
        _tokenRepository = tokenRepository;
        _twoFactorService = twoFactorService;
        _emailService = emailService;
    }

    public async Task<PasswordRecoveryResponseDto> Handle(RequestPasswordRecoveryCommand request, CancellationToken cancellationToken)
    {
        const string genericMessage = "If an account with this email exists, password recovery instructions have been sent.";
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();

        // 1. Check Staff first
        if (_staffRepository != null)
        {
            var staff = await _staffRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);
            if (staff != null && staff.DeletedAt == null && staff.IsActive())
            {
                var existingStaffTokens = await _tokenRepository.GetActiveTokensByStaffIdAsync(staff.StaffId, AuthTokenTypes.PasswordReset, cancellationToken);
                foreach (var t in existingStaffTokens)
                {
                    t.Revoke();
                }

                var (plainStaffToken, tokenStaffHash) = _twoFactorService.GeneratePasswordResetOtp();
                var resetStaffToken = new AuthToken
                {
                    StaffId = staff.StaffId,
                    TokenType = AuthTokenTypes.PasswordReset,
                    TokenHash = tokenStaffHash,
                    ExpiresAt = DateTime.UtcNow.AddMinutes(15),
                    AttemptCount = 0,
                    RequestedIpAddress = request.IpAddress,
                    CreatedAt = DateTime.UtcNow
                };

                await _tokenRepository.AddAsync(resetStaffToken, cancellationToken);
                await _tokenRepository.SaveChangesAsync(cancellationToken);
                await _emailService.SendPasswordResetEmailAsync(staff.Email, plainStaffToken, cancellationToken);

                return new PasswordRecoveryResponseDto
                {
                    Email = staff.Email,
                    Message = genericMessage,
                    DevResetToken = plainStaffToken
                };
            }
        }

        // 2. Check User
        var user = await _userRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        if (user == null || user.DeletedAt != null || !user.IsActive())
        {
            return new PasswordRecoveryResponseDto
            {
                Email = request.Email,
                Message = genericMessage
            };
        }

        // Revoke any previous active password reset tokens
        var existingTokens = await _tokenRepository.GetActiveTokensByUserIdAsync(user.UserId, AuthTokenTypes.PasswordReset, cancellationToken);
        foreach (var t in existingTokens)
        {
            t.Revoke();
        }

        // Generate reset token (15-minute validity)
        var (plainToken, tokenHash) = _twoFactorService.GeneratePasswordResetOtp();

        var resetToken = new AuthToken
        {
            UserId = user.UserId,
            TokenType = AuthTokenTypes.PasswordReset,
            TokenHash = tokenHash,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            AttemptCount = 0,
            RequestedIpAddress = request.IpAddress,
            CreatedAt = DateTime.UtcNow
        };

        await _tokenRepository.AddAsync(resetToken, cancellationToken);
        await _tokenRepository.SaveChangesAsync(cancellationToken);

        await _emailService.SendPasswordResetEmailAsync(user.Email, plainToken, cancellationToken);

        return new PasswordRecoveryResponseDto
        {
            Email = user.Email,
            Message = genericMessage,
            DevResetToken = plainToken
        };
    }
}
