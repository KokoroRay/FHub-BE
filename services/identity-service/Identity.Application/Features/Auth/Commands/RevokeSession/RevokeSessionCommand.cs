using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Auth.Commands.RevokeSession;

public record RevokeSessionCommand(int SessionId, int CurrentUserId, bool IsAdmin = false) : IRequest<RevokeSessionResponseDto>;

public class RevokeSessionCommandHandler : IRequestHandler<RevokeSessionCommand, RevokeSessionResponseDto>
{
    private readonly IIdentityDbContext _context;

    public RevokeSessionCommandHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<RevokeSessionResponseDto> Handle(RevokeSessionCommand command, CancellationToken cancellationToken)
    {
        var session = await _context.ActiveSessions
            .FirstOrDefaultAsync(s => s.SessionId == command.SessionId, cancellationToken);

        if (session == null)
        {
            throw new NotFoundException("ActiveSession", command.SessionId);
        }

        if (session.UserId != command.CurrentUserId && !command.IsAdmin)
        {
            throw new ForbiddenException("You do not have permission to revoke this session.");
        }

        session.RevokedAt = DateTime.UtcNow;
        session.RevokedReason = command.IsAdmin ? "Revoked by Administrator" : "Revoked by user";
        await _context.SaveChangesAsync(cancellationToken);

        return new RevokeSessionResponseDto
        {
            SessionId = session.SessionId,
            Success = true,
            Message = "Session successfully revoked."
        };
    }
}
