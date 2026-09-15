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

        // 1. Locate and validate reset token
        var resetToken = await _context.PasswordResetTokens
            .FirstOrDefaultAsync(t => t.Token == tokenString, cancellationToken);

        if (resetToken == null || resetToken.IsUsed || resetToken.ExpiresAt < DateTime.UtcNow)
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

        // 3. Update password hash
        user.PasswordHash = _passwordHasher.HashPassword(req.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;

        // 4. Mark reset token as used
        resetToken.IsUsed = true;

        // 5. Enterprise Security: Revoke all active sessions and refresh tokens on password change
        var activeSessions = await _context.ActiveSessions
            .Where(s => s.UserId == user.UserId && !s.IsRevoked)
            .ToListAsync(cancellationToken);

        foreach (var session in activeSessions)
        {
            session.IsRevoked = true;
        }

        var refreshTokens = await _context.RefreshTokens
            .Where(rt => rt.UserId == user.UserId && !rt.IsRevoked)
            .ToListAsync(cancellationToken);

        foreach (var rt in refreshTokens)
        {
            rt.IsRevoked = true;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
