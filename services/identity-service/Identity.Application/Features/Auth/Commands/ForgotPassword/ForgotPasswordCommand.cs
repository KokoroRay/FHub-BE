using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;

namespace Identity.Application.Features.Auth.Commands.ForgotPassword;

public record ForgotPasswordCommand(ForgotPasswordRequest Request) : IRequest<ForgotPasswordResponseDto>;

public class ForgotPasswordCommandHandler : IRequestHandler<ForgotPasswordCommand, ForgotPasswordResponseDto>
{
    private readonly IIdentityDbContext _context;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public ForgotPasswordCommandHandler(IIdentityDbContext context, IJwtTokenGenerator jwtTokenGenerator)
    {
        _context = context;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<ForgotPasswordResponseDto> Handle(ForgotPasswordCommand command, CancellationToken cancellationToken)
    {
        var normalizedEmail = command.Request.Email.Trim().ToLowerInvariant();

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken);

        // Anti-enumeration protection: Return generic success message even if email is not registered
        if (user == null)
        {
            return new ForgotPasswordResponseDto
            {
                Message = "If your email is registered in our system, you will receive password reset instructions shortly.",
                ResetToken = null
            };
        }

        // Invalidate any existing unused reset tokens for this user
        var activeTokens = await _context.PasswordResetTokens
            .Where(t => t.UserId == user.UserId && t.UsedAt == null && t.ExpiresAt > DateTime.UtcNow)
            .ToListAsync(cancellationToken);

        foreach (var activeToken in activeTokens)
        {
            activeToken.UsedAt = DateTime.UtcNow;
        }

        // Generate a new secure reset token valid for 15 minutes (SHA-256 hash stored in DB)
        var tokenString = _jwtTokenGenerator.GenerateResetToken();
        var tokenHash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(tokenString));
        var resetToken = new PasswordResetToken
        {
            UserId = user.UserId,
            TokenHash = tokenHash,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            UsedAt = null
        };

        await _context.PasswordResetTokens.AddAsync(resetToken, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return new ForgotPasswordResponseDto
        {
            Message = "If your email is registered in our system, you will receive password reset instructions shortly.",
            ResetToken = tokenString
        };
    }
}
