using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Auth.Commands.ResetPassword;

public record ResetPasswordCommand(ResetPasswordRequest Request) : IRequest<bool>;

public class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand, bool>
{
    private readonly IIdentityDbContext _context;
    private readonly IPasswordHasher _passwordHasher;

    public ResetPasswordCommandHandler(IIdentityDbContext context, IPasswordHasher passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    public async Task<bool> Handle(ResetPasswordCommand command, CancellationToken cancellationToken)
    {
        var req = command.Request;
        var tokenString = req.Token.Trim();
        var tokenHash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(tokenString));

        // 1. Locate and validate reset token
        var resetToken = await _context.PasswordResetTokens
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (resetToken == null || resetToken.UsedAt != null || resetToken.ExpiresAt < DateTime.UtcNow)
        {
            throw new BadRequestException("Invalid or expired password reset token.");
        }

        // 2. Locate associated user
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.UserId == resetToken.UserId, cancellationToken);

        if (user == null)
        {
            throw new NotFoundException("User", resetToken.UserId);
        }

        // 3. Update password hash and increment TokenVersion
        user.PasswordHash = _passwordHasher.HashPassword(req.NewPassword);
        user.TokenVersion++;
        user.FailedLoginCount = 0;
        user.LockoutUntil = null;
        user.UpdatedAt = DateTime.UtcNow;

        // 4. Mark reset token as used
        resetToken.UsedAt = DateTime.UtcNow;

        // 5. Enterprise Security: Revoke all active sessions and refresh tokens on password change
        var activeSessions = await _context.ActiveSessions
            .Where(s => s.UserId == user.UserId && s.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var session in activeSessions)
        {
            session.RevokedAt = DateTime.UtcNow;
            session.RevokedReason = "Password changed";
        }

        var refreshTokens = await _context.RefreshTokens
            .Where(rt => rt.UserId == user.UserId && rt.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var rt in refreshTokens)
        {
            rt.RevokedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
