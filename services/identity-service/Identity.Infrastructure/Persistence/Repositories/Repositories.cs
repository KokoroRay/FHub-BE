using Microsoft.EntityFrameworkCore;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Infrastructure.Persistence.Context;

namespace Identity.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly IdentityDbContext _context;

    public UserRepository(IdentityDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(long userId, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToUpperInvariant();
        return await _context.Users
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalized, cancellationToken);
    }

    public async Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);
    }

    public async Task<List<string>> GetRolesByUserIdAsync(long userId, CancellationToken cancellationToken = default)
    {
        return await _context.UserRoles
            .Where(ur => ur.UserId == userId && ur.RevokedAt == null && (ur.ExpiresAt == null || ur.ExpiresAt > DateTime.UtcNow))
            .Join(_context.Roles.Where(r => r.IsActive),
                ur => ur.RoleId,
                r => r.RoleId,
                (ur, r) => r.RoleCode)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        await _context.Users.AddAsync(user, cancellationToken);
    }

    public async Task AssignRoleAsync(long userId, string roleCode, CancellationToken cancellationToken = default)
    {
        var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleCode == roleCode, cancellationToken);
        if (role == null) return;

        var existing = await _context.UserRoles
            .FirstOrDefaultAsync(ur => ur.UserId == userId && ur.RoleId == role.RoleId, cancellationToken);

        if (existing == null)
        {
            await _context.UserRoles.AddAsync(new UserRole
            {
                UserId = userId,
                RoleId = role.RoleId,
                AssignedAt = DateTime.UtcNow
            }, cancellationToken);
        }
        else if (existing.RevokedAt != null)
        {
            existing.RevokedAt = null;
            existing.AssignedAt = DateTime.UtcNow;
        }
    }

    public async Task RevokeRoleAsync(long userId, string roleCode, CancellationToken cancellationToken = default)
    {
        var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleCode == roleCode, cancellationToken);
        if (role == null) return;

        var existing = await _context.UserRoles
            .FirstOrDefaultAsync(ur => ur.UserId == userId && ur.RoleId == role.RoleId && ur.RevokedAt == null, cancellationToken);

        if (existing != null)
        {
            existing.RevokedAt = DateTime.UtcNow;
        }
    }

    public async Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken = default)
    {
        var adminRole = await _context.Roles.FirstOrDefaultAsync(r => r.RoleCode == Identity.Domain.Constants.RoleConstants.Admin, cancellationToken);
        if (adminRole == null) return 0;

        return await _context.UserRoles
            .CountAsync(ur => ur.RoleId == adminRole.RoleId && ur.RevokedAt == null && (ur.ExpiresAt == null || ur.ExpiresAt > DateTime.UtcNow), cancellationToken);
    }

    public async Task EnsureGovernanceAccountAsync(long userId, string roleCode, CancellationToken cancellationToken = default)
    {
        try
        {
            var govRole = roleCode.ToUpperInvariant() switch
            {
                "ADMIN" => "ADMIN",
                "COMMUNITYMODERATOR" or "MODERATOR" => "COMMUNITYMODERATOR",
                "STAFF" => "STAFF",
                _ => "USER"
            };

            await _context.Database.ExecuteSqlRawAsync(
                @"INSERT INTO ""Governance"".""GovernanceAccounts"" (""UserId"", ""GovernanceRole"", ""IsActive"", ""CreatedAt"", ""UpdatedAt"")
                  VALUES ({0}, {1}, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
                  ON CONFLICT (""UserId"") DO NOTHING;",
                new object[] { userId, govRole },
                cancellationToken);
        }
        catch
        {
            // Ignore if Governance table or schema is not accessible in this context
        }
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}

public sealed class UserSessionRepository : IUserSessionRepository
{
    private readonly IdentityDbContext _context;

    public UserSessionRepository(IdentityDbContext context)
    {
        _context = context;
    }

    public async Task<UserSession?> GetByIdAsync(long sessionId, CancellationToken cancellationToken = default)
    {
        return await _context.UserSessions
            .Include(s => s.Device)
            .FirstOrDefaultAsync(s => s.SessionId == sessionId, cancellationToken);
    }

    public async Task<UserSession?> GetByRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken = default)
    {
        return await _context.UserSessions
            .Include(s => s.Device)
            .FirstOrDefaultAsync(s => s.RefreshTokenHash == refreshTokenHash, cancellationToken);
    }

    public async Task<List<UserSession>> GetActiveSessionsByUserIdAsync(long userId, CancellationToken cancellationToken = default)
    {
        return await _context.UserSessions
            .Include(s => s.Device)
            .Where(s => s.UserId == userId && s.RevokedAt == null && s.RefreshTokenExpiresAt > DateTime.UtcNow)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<UserSession> Items, int TotalCount)> GetSessionsPagedAsync(
        long userId,
        bool activeOnly,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.UserSessions
            .AsNoTracking()
            .Where(s => s.UserId == userId);

        if (activeOnly)
        {
            query = query.Where(s => s.RevokedAt == null && s.RefreshTokenExpiresAt > DateTime.UtcNow);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(s => s.LastActiveAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task AddAsync(UserSession session, CancellationToken cancellationToken = default)
    {
        await _context.UserSessions.AddAsync(session, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}

public sealed class UserDeviceRepository : IUserDeviceRepository
{
    private readonly IdentityDbContext _context;

    public UserDeviceRepository(IdentityDbContext context)
    {
        _context = context;
    }

    public async Task<UserDevice?> GetByIdAsync(long deviceId, CancellationToken cancellationToken = default)
    {
        return await _context.UserDevices
            .FirstOrDefaultAsync(d => d.DeviceId == deviceId, cancellationToken);
    }

    public async Task<UserDevice?> GetByUserAndFingerprintAsync(long userId, string fingerprint, CancellationToken cancellationToken = default)
    {
        return await _context.UserDevices
            .FirstOrDefaultAsync(d => d.UserId == userId && d.DeviceFingerprint == fingerprint, cancellationToken);
    }

    public async Task<List<UserDevice>> GetDevicesByUserIdAsync(long userId, CancellationToken cancellationToken = default)
    {
        return await _context.UserDevices
            .Where(d => d.UserId == userId)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(UserDevice device, CancellationToken cancellationToken = default)
    {
        await _context.UserDevices.AddAsync(device, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}

public sealed class AuthTokenRepository : IAuthTokenRepository
{
    private readonly IdentityDbContext _context;

    public AuthTokenRepository(IdentityDbContext context)
    {
        _context = context;
    }

    public async Task<AuthToken?> GetByTokenHashAsync(string tokenHash, string tokenType, CancellationToken cancellationToken = default)
    {
        return await _context.AuthTokens
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash && t.TokenType == tokenType, cancellationToken);
    }

    public async Task<List<AuthToken>> GetActiveTokensByUserIdAsync(long userId, string tokenType, CancellationToken cancellationToken = default)
    {
        return await _context.AuthTokens
            .Where(t => t.UserId == userId && t.TokenType == tokenType && t.UsedAt == null && t.RevokedAt == null && t.ExpiresAt > DateTime.UtcNow)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(AuthToken token, CancellationToken cancellationToken = default)
    {
        await _context.AuthTokens.AddAsync(token, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}

public sealed class ExternalLoginRepository : IExternalLoginRepository
{
    private readonly IdentityDbContext _context;

    public ExternalLoginRepository(IdentityDbContext context)
    {
        _context = context;
    }

    public async Task<ExternalLogin?> GetByProviderAndProviderUserIdAsync(string provider, string providerUserId, CancellationToken cancellationToken = default)
    {
        return await _context.ExternalLogins
            .FirstOrDefaultAsync(e => e.Provider == provider && e.ProviderUserId == providerUserId, cancellationToken);
    }

    public async Task<ExternalLogin?> GetByUserIdAndProviderAsync(long userId, string provider, CancellationToken cancellationToken = default)
    {
        return await _context.ExternalLogins
            .FirstOrDefaultAsync(e => e.UserId == userId && e.Provider == provider, cancellationToken);
    }

    public async Task AddAsync(ExternalLogin externalLogin, CancellationToken cancellationToken = default)
    {
        await _context.ExternalLogins.AddAsync(externalLogin, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}

public sealed class LoginAttemptRepository : ILoginAttemptRepository
{
    private readonly IdentityDbContext _context;

    public LoginAttemptRepository(IdentityDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(LoginAttempt attempt, CancellationToken cancellationToken = default)
    {
        await _context.LoginAttempts.AddAsync(attempt, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
