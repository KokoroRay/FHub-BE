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
        var query = _context.ActiveSessions.Where(s => s.UserId == command.UserId && !s.IsRevoked);

        if (command.SessionId.HasValue && command.SessionId.Value > 0)
        {
            query = query.Where(s => s.SessionId == command.SessionId.Value);
        }
        else if (!string.IsNullOrWhiteSpace(command.SessionToken))
        {
            query = query.Where(s => s.SessionToken == command.SessionToken);
        }

        var sessionsToRevoke = await query.ToListAsync(cancellationToken);

        foreach (var session in sessionsToRevoke)
        {
            session.IsRevoked = true;
        }

        // Also revoke all refresh tokens created before or equal to this logout if specific session wasn't found or as part of clean logout
        if (command.SessionId.HasValue)
        {
            var refreshTokens = await _context.RefreshTokens
                .Where(rt => rt.UserId == command.UserId && !rt.IsRevoked)
                .OrderByDescending(rt => rt.CreatedAt)
                .Take(1)
                .ToListAsync(cancellationToken);

            foreach (var rt in refreshTokens)
            {
                rt.IsRevoked = true;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
