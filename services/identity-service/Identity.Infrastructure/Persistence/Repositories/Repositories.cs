using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs.Staff;
using Identity.Application.DTOs.Users;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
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
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken);
        if (user != null)
        {
            var staffRole = await _context.Staff
                .Where(s => s.NormalizedEmail == user.NormalizedEmail && s.DeletedAt == null)
                .Join(_context.Roles.Where(r => r.IsActive), s => s.RoleId, r => r.RoleId, (s, r) => r.RoleCode)
                .FirstOrDefaultAsync(cancellationToken);

            if (!string.IsNullOrEmpty(staffRole))
                return new List<string> { staffRole };

            if (user.IsAlumni())
                return new List<string> { Identity.Domain.Constants.RoleConstants.Alumni, Identity.Domain.Constants.RoleConstants.Student };
        }

        return new List<string> { Identity.Domain.Constants.RoleConstants.Student };
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        await _context.Users.AddAsync(user, cancellationToken);
    }

    public async Task AssignRoleAsync(long userId, string roleCode, CancellationToken cancellationToken = default)
    {
        var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleCode == roleCode, cancellationToken);
        if (role == null) return;

        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken);
        if (user == null) return;

        var staff = await _context.Staff.FirstOrDefaultAsync(s => s.NormalizedEmail == user.NormalizedEmail, cancellationToken);
        if (staff != null)
        {
            staff.RoleId = role.RoleId;
            staff.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            await _context.Staff.AddAsync(new Staff
            {
                RoleId = role.RoleId,
                Email = user.Email,
                NormalizedEmail = user.NormalizedEmail,
                PasswordHash = user.PasswordHash,
                StaffCode = user.StudentCode ?? $"STF{userId:D3}",
                AccountStatus = "ACTIVE",
                EmailVerifiedAt = user.EmailVerifiedAt,
                VerificationStatus = user.VerificationStatus,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }, cancellationToken);
        }
    }

    public async Task RevokeRoleAsync(long userId, string roleCode, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken);
        if (user == null) return;

        var staff = await _context.Staff.FirstOrDefaultAsync(s => s.NormalizedEmail == user.NormalizedEmail, cancellationToken);
        if (staff != null)
        {
            var studentRole = await _context.Roles.FirstOrDefaultAsync(r => r.RoleCode == Identity.Domain.Constants.RoleConstants.Student, cancellationToken);
            if (studentRole != null)
            {
                staff.RoleId = studentRole.RoleId;
            }
            else
            {
                staff.DeletedAt = DateTime.UtcNow;
            }
        }
    }

    public async Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken = default)
    {
        var adminRole = await _context.Roles.FirstOrDefaultAsync(r => r.RoleCode == Identity.Domain.Constants.RoleConstants.Admin, cancellationToken);
        if (adminRole == null) return 0;

        return await _context.Staff
            .CountAsync(s => s.RoleId == adminRole.RoleId && s.DeletedAt == null && s.AccountStatus == "ACTIVE", cancellationToken);
    }

    public async Task EnsureGovernanceAccountAsync(long userId, string roleCode, CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.Database.ExecuteSqlRawAsync(
                @"INSERT INTO ""Governance"".""GovernanceAccounts"" (""StaffId"", ""IsActive"", ""CreatedAt"", ""UpdatedAt"")
                  VALUES ({0}, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
                  ON CONFLICT (""StaffId"") DO NOTHING;",
                new object[] { userId },
                cancellationToken);
        }
        catch
        {
            // Ignore if Governance table or schema is not accessible in this context
        }
    }

    public async Task EnsureProfileAsync(long userId, string fullName, CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.Database.ExecuteSqlRawAsync(
                @"INSERT INTO ""Profile"".""UserProfiles"" (""UserId"", ""FullName"", ""ProfileVisibility"", ""CreatedAt"", ""UpdatedAt"")
                  VALUES ({0}, {1}, 'PUBLIC', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
                  ON CONFLICT (""UserId"") DO UPDATE SET ""FullName"" = EXCLUDED.""FullName"";",
                new object[] { userId, fullName },
                cancellationToken);
        }
        catch
        {
            // Ignore if Profile schema is not accessible in this context
        }
    }

    public async Task<(List<UserSummaryDto> Items, int TotalCount)> GetUsersPagedAsync(
        string? search,
        string? role,
        string? campus,
        string? status,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Users
            .AsNoTracking()
            .Where(u => u.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToUpperInvariant();
            query = query.Where(u =>
                u.NormalizedEmail.Contains(s) ||
                (u.StudentCode != null && u.StudentCode.ToUpper().Contains(s)));
        }

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(u => u.AccountStatus == status.ToUpperInvariant());
        }

        if (isActive.HasValue)
        {
            if (isActive.Value)
            {
                query = query.Where(u => u.AccountStatus == "ACTIVE");
            }
            else
            {
                query = query.Where(u => u.AccountStatus != "ACTIVE");
            }
        }

        if (!string.IsNullOrWhiteSpace(role) && !role.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedRole = role.Trim().ToUpperInvariant();
            query = query.Where(u => _context.Staff
                .Any(s => s.NormalizedEmail == u.NormalizedEmail && s.DeletedAt == null &&
                          _context.Roles.Any(r => r.RoleId == s.RoleId && r.IsActive && r.RoleCode.ToUpper() == normalizedRole)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var userEmails = users.Select(u => u.NormalizedEmail).ToList();

        var rolesMap = await _context.Staff
            .Where(s => userEmails.Contains(s.NormalizedEmail) && s.DeletedAt == null)
            .Join(_context.Roles.Where(r => r.IsActive),
                s => s.RoleId,
                r => r.RoleId,
                (s, r) => new { s.NormalizedEmail, r.RoleCode })
            .ToListAsync(cancellationToken);

        // Optional profile enrichment from Profile schema if present
        var profileMap = new Dictionary<long, (string FullName, string? AvatarUrl)>();
        try
        {
            var userIds = users.Select(u => u.UserId).ToList();
            var userIdsStr = string.Join(",", userIds);
            if (!string.IsNullOrEmpty(userIdsStr))
            {
                var conn = _context.Database.GetDbConnection();
                if (conn.State != System.Data.ConnectionState.Open)
                {
                    await conn.OpenAsync(cancellationToken);
                }
                using var cmd = conn.CreateCommand();
                cmd.CommandText = $@"SELECT ""UserId"", ""FullName"", ""AvatarUrl"" FROM ""Profile"".""UserProfiles"" WHERE ""UserId"" IN ({userIdsStr})";
                using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    var uid = reader.GetInt64(0);
                    var fname = reader.IsDBNull(1) ? "" : reader.GetString(1);
                    var avatar = reader.IsDBNull(2) ? null : reader.GetString(2);
                    profileMap[uid] = (fname, avatar);
                }
            }
        }
        catch
        {
            // Fallback if Profile schema is separate
        }

        var items = users.Select(u =>
        {
            var userRoles = rolesMap.Where(r => r.NormalizedEmail == u.NormalizedEmail).Select(r => r.RoleCode).ToList();
            if (!userRoles.Any())
            {
                userRoles = u.IsAlumni()
                    ? new List<string> { RoleConstants.Alumni, RoleConstants.Student }
                    : new List<string> { RoleConstants.Student };
            }
            var primaryRole = userRoles.FirstOrDefault() ?? RoleConstants.Student;

            var campusCode = ResolveCampusFromStudentCode(u.StudentCode);
            string displayName;
            string? avatarUrl = null;
            if (profileMap.TryGetValue(u.UserId, out var prof) && !string.IsNullOrWhiteSpace(prof.FullName))
            {
                displayName = prof.FullName;
                avatarUrl = prof.AvatarUrl;
            }
            else if (primaryRole.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                displayName = "System Administrator";
            }
            else
            {
                var emailPrefix = u.Email.Split('@')[0];
                displayName = System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(emailPrefix.Replace('.', ' ').Replace('_', ' '));
            }

            return new UserSummaryDto
            {
                UserId = u.UserId,
                Email = u.Email,
                FullName = displayName,
                AvatarUrl = avatarUrl,
                StudentCode = u.StudentCode,
                Role = primaryRole,
                Roles = userRoles,
                Campus = campusCode,
                Major = "Software Engineering",
                AccountStatus = u.AccountStatus,
                VerificationStatus = u.VerificationStatus,
                IsActive = u.AccountStatus == AccountStatusConstants.Active && u.DeletedAt == null,
                Karma = 0,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt
            };
        }).ToList();

        if (!string.IsNullOrWhiteSpace(campus) && !campus.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            items = items.Where(i => i.Campus.Equals(campus, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return (items, totalCount);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // GetUserDetailAsync
    // ─────────────────────────────────────────────────────────────────────────

    public async Task<UserDetailDto?> GetUserDetailAsync(long userId, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken);

        if (user == null) return null;

        // Roles
        var roles = await GetRolesByUserIdAsync(userId, cancellationToken);
        var primaryRole = roles.FirstOrDefault() ?? RoleConstants.Student;

        // Campus
        var campusCode = ResolveCampusFromStudentCode(user.StudentCode);

        // Profile enrichment
        string displayName;
        string? avatarUrl = null;
        try
        {
            var conn = _context.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open)
                await conn.OpenAsync(cancellationToken);

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"SELECT ""FullName"", ""AvatarUrl"" FROM ""Profile"".""UserProfiles"" WHERE ""UserId"" = @uid";
            var p = cmd.CreateParameter();
            p.ParameterName = "@uid";
            p.Value = userId;
            cmd.Parameters.Add(p);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                displayName = reader.IsDBNull(0) ? BuildDisplayName(user, primaryRole) : reader.GetString(0);
                avatarUrl = reader.IsDBNull(1) ? null : reader.GetString(1);
            }
            else
            {
                displayName = BuildDisplayName(user, primaryRole);
            }
        }
        catch
        {
            displayName = BuildDisplayName(user, primaryRole);
        }

        // Status History
        var history = await GetStatusHistoryAsync(userId, cancellationToken);

        return new UserDetailDto
        {
            UserId = user.UserId,
            Email = user.Email,
            FullName = displayName,
            AvatarUrl = avatarUrl,
            StudentCode = user.StudentCode,
            Role = primaryRole,
            Roles = roles,
            Campus = campusCode,
            Major = "Software Engineering",
            AccountStatus = user.AccountStatus,
            VerificationStatus = user.VerificationStatus,
            IsActive = user.AccountStatus == AccountStatusConstants.Active && user.DeletedAt == null,
            Karma = 0,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            // Security fields
            EmailVerifiedAt = user.EmailVerifiedAt,
            VerificationMethod = user.VerificationMethod,
            VerifiedAt = user.VerifiedAt,
            TwoFactorEnabled = user.TwoFactorEnabled,
            TwoFactorMethod = user.TwoFactorMethod,
            FailedLoginCount = user.FailedLoginCount,
            LockedUntil = user.LockedUntil,
            PasswordChangedAt = user.PasswordChangedAt,
            DeletedAt = user.DeletedAt,
            UpdatedAt = user.UpdatedAt,
            StatusHistory = history
        };
    }

    // ─────────────────────────────────────────────────────────────────────────
    // GetStatusHistoryAsync
    // ─────────────────────────────────────────────────────────────────────────

    public async Task<List<AccountStatusHistoryDto>> GetStatusHistoryAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.AccountStatusHistory
            .AsNoTracking()
            .Where(h => h.UserId == userId)
            .OrderByDescending(h => h.ChangedAt)
            .Select(h => new AccountStatusHistoryDto
            {
                StatusHistoryId = h.StatusHistoryId,
                OldStatus = h.OldStatus,
                NewStatus = h.NewStatus,
                Reason = h.Reason,
                ChangeSource = h.ChangeSource,
                ChangedAt = h.ChangedAt
            })
            .ToListAsync(cancellationToken);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // UpdateAccountStatusAsync
    // ─────────────────────────────────────────────────────────────────────────

    public async Task UpdateAccountStatusAsync(
        long userId,
        string newStatus,
        string? reason,
        string changeSource,
        long? adminActorId,
        CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken);
        if (user == null) return;

        var oldStatus = user.AccountStatus;
        user.AccountStatus = newStatus;
        user.UpdatedAt = DateTime.UtcNow;

        // Write AccountStatusHistory record
        var historyEntry = new AccountStatusHistory
        {
            UserId = userId,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            Reason = reason,
            ChangeSource = changeSource,
            ChangedAt = DateTime.UtcNow
        };
        await _context.AccountStatusHistory.AddAsync(historyEntry, cancellationToken);

        // Revoke all active sessions when suspending or deleting
        if (newStatus.Equals(AccountStatusConstants.Suspended, StringComparison.OrdinalIgnoreCase)
            || newStatus.Equals(AccountStatusConstants.Deleted, StringComparison.OrdinalIgnoreCase))
        {
            await RevokeAllActiveSessionsAsync(userId, $"{changeSource}: status changed to {newStatus}", cancellationToken);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // SoftDeleteAsync
    // ─────────────────────────────────────────────────────────────────────────

    public async Task SoftDeleteAsync(
        long userId,
        string? reason,
        long? adminActorId,
        CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken);
        if (user == null) return;

        var oldStatus = user.AccountStatus;
        var now = DateTime.UtcNow;

        user.AccountStatus = AccountStatusConstants.Deleted;
        user.DeletedAt = now;
        user.UpdatedAt = now;
        // Increment token version to invalidate all issued JWTs
        user.TokenVersion++;

        // Write AccountStatusHistory record
        await _context.AccountStatusHistory.AddAsync(new AccountStatusHistory
        {
            UserId = userId,
            OldStatus = oldStatus,
            NewStatus = AccountStatusConstants.Deleted,
            Reason = reason,
            ChangeSource = ChangeSourceConstants.AdminAction,
            ChangedAt = now
        }, cancellationToken);

        // Revoke all active sessions
        await RevokeAllActiveSessionsAsync(userId, $"Account deleted by admin (actor: {adminActorId})", cancellationToken);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // MarkUserVerifiedAsync
    // ─────────────────────────────────────────────────────────────────────────

    public async Task MarkUserVerifiedAsync(
        long userId,
        string verificationMethod,
        CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken);
        if (user == null) return;

        user.VerificationStatus = VerificationStatusConstants.Verified;
        user.VerificationMethod = verificationMethod;
        user.VerifiedAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private helpers
    // ─────────────────────────────────────────────────────────────────────────

    private async Task RevokeAllActiveSessionsAsync(
        long userId,
        string revokeReason,
        CancellationToken cancellationToken)
    {
        var activeSessions = await _context.AccountSessions
            .Where(s => s.UserId == userId
                && s.RevokedAt == null
                && s.RefreshTokenExpiresAt > DateTime.UtcNow)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        foreach (var session in activeSessions)
        {
            session.RevokedAt = now;
            session.RevokeReason = revokeReason.Length > 255
                ? revokeReason[..255]
                : revokeReason;
        }
    }

    private static string ResolveCampusFromStudentCode(string? studentCode)
    {
        if (string.IsNullOrEmpty(studentCode)) return "HL";
        var prefix = studentCode[..Math.Min(2, studentCode.Length)].ToUpperInvariant();
        return prefix switch
        {
            "QE" => "QN",
            "CE" => "CT",
            "DE" => "DN",
            "SE" or "HE" => "HL",
            _ => "HL"
        };
    }

    private static string BuildDisplayName(User user, string primaryRole)
    {
        if (primaryRole.Equals(RoleConstants.Admin, StringComparison.OrdinalIgnoreCase))
            return "System Administrator";

        var emailPrefix = user.Email.Split('@')[0];
        return System.Globalization.CultureInfo.CurrentCulture.TextInfo
            .ToTitleCase(emailPrefix.Replace('.', ' ').Replace('_', ' '));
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

    public async Task<List<UserSession>> GetActiveSessionsByStaffIdAsync(long staffId, CancellationToken cancellationToken = default)
    {
        return await _context.UserSessions
            .Include(s => s.Device)
            .Where(s => s.StaffId == staffId && s.RevokedAt == null && s.RefreshTokenExpiresAt > DateTime.UtcNow)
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

    public async Task<UserDevice?> GetByStaffAndFingerprintAsync(long staffId, string fingerprint, CancellationToken cancellationToken = default)
    {
        return await _context.UserDevices
            .FirstOrDefaultAsync(d => d.StaffId == staffId && d.DeviceFingerprint == fingerprint, cancellationToken);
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

    public async Task<List<AuthToken>> GetActiveTokensByStaffIdAsync(long staffId, string tokenType, CancellationToken cancellationToken = default)
    {
        return await _context.AuthTokens
            .Where(t => t.StaffId == staffId && t.TokenType == tokenType && t.UsedAt == null && t.RevokedAt == null && t.ExpiresAt > DateTime.UtcNow)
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

public sealed class StaffRepository : IStaffRepository
{
    private readonly IdentityDbContext _context;

    public StaffRepository(IdentityDbContext context)
    {
        _context = context;
    }

    public async Task<Staff?> GetByIdAsync(long staffId, CancellationToken cancellationToken = default)
    {
        return await _context.Staff
            .Include(s => s.Role)
            .FirstOrDefaultAsync(s => s.StaffId == staffId, cancellationToken);
    }

    public async Task<Staff?> GetByStaffCodeAsync(string staffCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(staffCode)) return null;
        var trimmed = staffCode.Trim().ToUpper();
        return await _context.Staff
            .Include(s => s.Role)
            .FirstOrDefaultAsync(s => s.StaffCode.ToUpper() == trimmed, cancellationToken);
    }

    public async Task<Staff?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToUpperInvariant();
        return await _context.Staff
            .Include(s => s.Role)
            .FirstOrDefaultAsync(s => s.NormalizedEmail == normalized, cancellationToken);
    }

    public async Task<Staff?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
    {
        return await _context.Staff
            .Include(s => s.Role)
            .FirstOrDefaultAsync(s => s.NormalizedEmail == normalizedEmail, cancellationToken);
    }

    public async Task<string?> GetRoleCodeByStaffIdAsync(long staffId, CancellationToken cancellationToken = default)
    {
        return await _context.Staff
            .Where(s => s.StaffId == staffId && s.DeletedAt == null)
            .Join(_context.Roles.Where(r => r.IsActive), s => s.RoleId, r => r.RoleId, (s, r) => r.RoleCode)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Role?> GetRoleByCodeAsync(string roleCode, CancellationToken cancellationToken = default)
    {
        var normalized = RoleConstants.NormalizeRole(roleCode) ?? roleCode.Trim();
        return await _context.Roles
            .FirstOrDefaultAsync(r => r.IsActive && r.RoleCode.ToUpper() == normalized.ToUpper(), cancellationToken);
    }

    public async Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Staff
            .Where(s => s.DeletedAt == null && s.AccountStatus == AccountStatusConstants.Active)
            .Join(_context.Roles.Where(r => r.IsActive && r.RoleCode == RoleConstants.Admin),
                s => s.RoleId,
                r => r.RoleId,
                (s, r) => s.StaffId)
            .CountAsync(cancellationToken);
    }

    public async Task<(List<StaffSummaryDto> Items, int TotalCount)> GetStaffPagedAsync(
        string? search,
        string? role,
        string? campus,
        string? status,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Staff
            .Include(s => s.Role)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var trimmedSearch = search.Trim().ToUpper();
            query = query.Where(s =>
                s.NormalizedEmail.Contains(trimmedSearch) ||
                s.StaffCode.ToUpper().Contains(trimmedSearch) ||
                (s.Role != null && (s.Role.RoleCode.ToUpper().Contains(trimmedSearch) || s.Role.RoleName.ToUpper().Contains(trimmedSearch))));
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            var normalizedRole = RoleConstants.NormalizeRole(role)?.ToUpper() ?? role.Trim().ToUpper();
            query = query.Where(s => s.Role != null && s.Role.RoleCode.ToUpper() == normalizedRole);
        }

        if (!string.IsNullOrWhiteSpace(campus))
        {
            var trimmedCampus = campus.Trim().ToUpper();
            query = query.Where(s => s.StaffCode.ToUpper().Contains(trimmedCampus));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var trimmedStatus = status.Trim().ToUpper();
            query = query.Where(s => s.AccountStatus.ToUpper() == trimmedStatus);
        }

        if (isActive.HasValue)
        {
            query = isActive.Value
                ? query.Where(s => s.AccountStatus == AccountStatusConstants.Active && s.DeletedAt == null)
                : query.Where(s => s.AccountStatus != AccountStatusConstants.Active || s.DeletedAt != null);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var staffList = await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = staffList.Select(s => new StaffSummaryDto
        {
            StaffId = s.StaffId,
            RoleId = s.RoleId,
            RoleCode = s.Role?.RoleCode ?? "Staff",
            RoleName = s.Role?.RoleName ?? s.Role?.RoleCode ?? "Staff",
            Email = s.Email,
            StaffCode = s.StaffCode,
            FullName = BuildDefaultDisplayName(s),
            Department = BuildDepartment(s.Role?.RoleCode),
            Campus = BuildCampus(s.StaffCode),
            AccountStatus = s.AccountStatus,
            IsActive = s.IsActive(),
            CreatedAt = s.CreatedAt,
            LastLoginAt = s.LastLoginAt
        }).ToList();

        return (items, totalCount);
    }

    public async Task<StaffDetailDto?> GetStaffDetailAsync(long staffId, CancellationToken cancellationToken = default)
    {
        var s = await _context.Staff
            .Include(s => s.Role)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.StaffId == staffId, cancellationToken);

        if (s == null) return null;

        var history = await GetStatusHistoryAsync(staffId, cancellationToken);

        return new StaffDetailDto
        {
            StaffId = s.StaffId,
            RoleId = s.RoleId,
            RoleCode = s.Role?.RoleCode ?? "Staff",
            RoleName = s.Role?.RoleName ?? s.Role?.RoleCode ?? "Staff",
            Email = s.Email,
            StaffCode = s.StaffCode,
            FullName = BuildDefaultDisplayName(s),
            Department = BuildDepartment(s.Role?.RoleCode),
            Campus = BuildCampus(s.StaffCode),
            AccountStatus = s.AccountStatus,
            IsActive = s.IsActive(),
            CreatedAt = s.CreatedAt,
            LastLoginAt = s.LastLoginAt,
            EmailVerifiedAt = s.EmailVerifiedAt,
            VerificationStatus = s.VerificationStatus,
            VerificationMethod = s.VerificationMethod,
            VerifiedAt = s.VerifiedAt,
            TwoFactorEnabled = s.TwoFactorEnabled,
            TwoFactorMethod = s.TwoFactorMethod,
            FailedLoginCount = s.FailedLoginCount,
            LockedUntil = s.LockedUntil,
            PasswordChangedAt = s.PasswordChangedAt,
            DeletedAt = s.DeletedAt,
            UpdatedAt = s.UpdatedAt,
            StatusHistory = history
        };
    }

    public async Task<List<AccountStatusHistoryDto>> GetStatusHistoryAsync(
        long staffId,
        CancellationToken cancellationToken = default)
    {
        return await _context.AccountStatusHistory
            .AsNoTracking()
            .Where(h => h.StaffId == staffId)
            .OrderByDescending(h => h.ChangedAt)
            .Select(h => new AccountStatusHistoryDto
            {
                StatusHistoryId = h.StatusHistoryId,
                OldStatus = h.OldStatus,
                NewStatus = h.NewStatus,
                Reason = h.Reason,
                ChangeSource = h.ChangeSource,
                ChangedAt = h.ChangedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateAccountStatusAsync(
        long staffId,
        string newStatus,
        string? reason,
        string changeSource,
        long? adminActorId,
        CancellationToken cancellationToken = default)
    {
        var staff = await _context.Staff
            .FirstOrDefaultAsync(s => s.StaffId == staffId, cancellationToken);
        if (staff == null) return;

        var oldStatus = staff.AccountStatus;
        staff.AccountStatus = newStatus;
        staff.UpdatedAt = DateTime.UtcNow;

        var historyEntry = new AccountStatusHistory
        {
            StaffId = staffId,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            Reason = reason,
            ChangeSource = changeSource,
            ChangedAt = DateTime.UtcNow
        };
        await _context.AccountStatusHistory.AddAsync(historyEntry, cancellationToken);

        if (newStatus.Equals(AccountStatusConstants.Suspended, StringComparison.OrdinalIgnoreCase)
            || newStatus.Equals(AccountStatusConstants.Deleted, StringComparison.OrdinalIgnoreCase))
        {
            await RevokeAllActiveStaffSessionsAsync(staffId, $"{changeSource}: status changed to {newStatus}", cancellationToken);
        }
    }

    public async Task SoftDeleteAsync(
        long staffId,
        string? reason,
        long? adminActorId,
        CancellationToken cancellationToken = default)
    {
        var staff = await _context.Staff
            .FirstOrDefaultAsync(s => s.StaffId == staffId, cancellationToken);
        if (staff == null) return;

        var oldStatus = staff.AccountStatus;
        var now = DateTime.UtcNow;

        staff.AccountStatus = AccountStatusConstants.Deleted;
        staff.DeletedAt = now;
        staff.UpdatedAt = now;
        staff.TokenVersion++;

        await _context.AccountStatusHistory.AddAsync(new AccountStatusHistory
        {
            StaffId = staffId,
            OldStatus = oldStatus,
            NewStatus = AccountStatusConstants.Deleted,
            Reason = reason,
            ChangeSource = ChangeSourceConstants.AdminAction,
            ChangedAt = now
        }, cancellationToken);

        await RevokeAllActiveStaffSessionsAsync(staffId, $"Staff account deleted by admin (actor: {adminActorId})", cancellationToken);
    }

    public async Task EnsureGovernanceAccountAsync(long staffId, string roleCode, CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.Database.ExecuteSqlRawAsync(
                @"INSERT INTO ""Governance"".""GovernanceAccounts"" (""StaffId"", ""IsActive"", ""CreatedAt"", ""UpdatedAt"")
                  VALUES ({0}, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)
                  ON CONFLICT (""StaffId"") DO NOTHING;",
                new object[] { staffId },
                cancellationToken);
        }
        catch
        {
            // Ignore if Governance table or schema is not accessible in this context
        }
    }

    private async Task RevokeAllActiveStaffSessionsAsync(
        long staffId,
        string revokeReason,
        CancellationToken cancellationToken)
    {
        var activeSessions = await _context.AccountSessions
            .Where(s => s.StaffId == staffId
                && s.RevokedAt == null
                && s.RefreshTokenExpiresAt > DateTime.UtcNow)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        foreach (var session in activeSessions)
        {
            session.RevokedAt = now;
            session.RevokeReason = revokeReason.Length > 255
                ? revokeReason[..255]
                : revokeReason;
        }
    }

    private static string BuildDefaultDisplayName(Staff s)
    {
        if (s.Role?.RoleCode.Equals(RoleConstants.Admin, StringComparison.OrdinalIgnoreCase) == true)
            return "System Administrator";

        var emailPrefix = s.Email.Split('@')[0];
        return System.Globalization.CultureInfo.CurrentCulture.TextInfo
            .ToTitleCase(emailPrefix.Replace('.', ' ').Replace('_', ' '));
    }

    private static string BuildDepartment(string? roleCode)
    {
        if (string.Equals(roleCode, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase))
            return "Trung tâm Phát triển CNTT";
        if (string.Equals(roleCode, RoleConstants.CommunityModerator, StringComparison.OrdinalIgnoreCase))
            return "Ban Kiểm duyệt Nội dung";
        if (string.Equals(roleCode, RoleConstants.SchoolRepresentative, StringComparison.OrdinalIgnoreCase))
            return "Phòng Quản lý Đào tạo";

        return "Phòng Công tác Sinh viên (IC-PDP)";
    }

    private static string BuildCampus(string? staffCode)
    {
        if (string.IsNullOrEmpty(staffCode)) return "HL";
        var upper = staffCode.ToUpperInvariant();
        if (upper.Contains("HCM") || upper.Contains("SG")) return "HCM";
        if (upper.Contains("DN") || upper.Contains("DAD")) return "DN";
        if (upper.Contains("CT") || upper.Contains("VCA")) return "CT";
        if (upper.Contains("QN") || upper.Contains("UIH")) return "QN";
        return "HL";
    }

    public async Task AddAsync(Staff staff, CancellationToken cancellationToken = default)
    {
        await _context.Staff.AddAsync(staff, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
