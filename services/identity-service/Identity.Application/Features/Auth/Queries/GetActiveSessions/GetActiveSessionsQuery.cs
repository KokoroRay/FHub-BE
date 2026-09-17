using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;

namespace Identity.Application.Features.Auth.Queries.GetActiveSessions;

public record GetActiveSessionsQuery(int UserId, int? CurrentSessionId = null) : IRequest<List<ActiveSessionDto>>;

public class GetActiveSessionsQueryHandler : IRequestHandler<GetActiveSessionsQuery, List<ActiveSessionDto>>
{
    private readonly IIdentityDbContext _context;

    public GetActiveSessionsQueryHandler(IIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<List<ActiveSessionDto>> Handle(GetActiveSessionsQuery query, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var sessions = await _context.ActiveSessions
            .Where(s => s.UserId == query.UserId && s.RevokedAt == null && s.ExpiresAt > now)
            .OrderByDescending(s => s.LoginAt)
            .Select(s => new ActiveSessionDto
            {
                SessionId = s.SessionId,
                UserId = s.UserId,
                DeviceName = s.DeviceName,
                DeviceType = s.DeviceType,
                IpAddress = s.IpAddress,
                LoginAt = s.LoginAt,
                LastActivityAt = s.LastActivityAt,
                ExpiresAt = s.ExpiresAt,
                IsRevoked = s.RevokedAt != null,
                IsCurrentSession = query.CurrentSessionId.HasValue && s.SessionId == query.CurrentSessionId.Value
            })
            .ToListAsync(cancellationToken);

        return sessions;
    }
}
