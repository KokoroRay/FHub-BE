using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.Interfaces;

namespace Identity.Application.Features.Auth.Commands.LogoutSession;

public record LogoutSessionCommand(int UserId, int? SessionId = null, string? SessionToken = null) : IRequest<bool>;

public class LogoutSessionCommandHandler : IRequestHandler<LogoutSessionCommand, bool>
{
    private readonly IIdentityDbContext _context;

    public LogoutSessionCommandHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(LogoutSessionCommand command, CancellationToken cancellationToken)
    {
        var query = _context.ActiveSessions.Where(s => s.UserId == command.UserId && s.RevokedAt == null);

        if (command.SessionId.HasValue && command.SessionId.Value > 0)
        {
            query = query.Where(s => s.SessionId == command.SessionId.Value);
        }

        var sessionsToRevoke = await query.ToListAsync(cancellationToken);

        foreach (var session in sessionsToRevoke)
        {
            session.RevokedAt = DateTime.UtcNow;
            session.RevokedReason = "User logged out";
        }

        if (command.SessionId.HasValue)
        {
            var refreshTokens = await _context.RefreshTokens
                .Where(rt => rt.UserId == command.UserId && rt.RevokedAt == null)
                .OrderByDescending(rt => rt.CreatedAt)
                .Take(1)
                .ToListAsync(cancellationToken);

            foreach (var rt in refreshTokens)
            {
                rt.RevokedAt = DateTime.UtcNow;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
