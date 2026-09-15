using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Infrastructure.Security;

public class AuthTokenService : IAuthTokenService
{
    private readonly IIdentityDbContext _context;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public AuthTokenService(IIdentityDbContext context, IJwtTokenGenerator jwtTokenGenerator)
    {
        _context = context;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<AuthResponseDto> IssueTokensAndRecordSessionAsync(
        User user,
        string? deviceName,
        string? deviceType,
        string? ipAddress,
        string? portal = null,
        CancellationToken cancellationToken = default)
    {
        // 1. Fetch User with Roles & Policies
        var userWithDetails = await _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.UserPolicies).ThenInclude(up => up.Policy)
            .FirstOrDefaultAsync(u => u.UserId == user.UserId, cancellationToken) ?? user;

        var rolesList = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var ur in userWithDetails.UserRoles)
        {
            if (ur.Role != null && !string.IsNullOrWhiteSpace(ur.Role.RoleName))
            {
                rolesList.Add(ur.Role.RoleName);
            }
        }

        // Default role if none found
        if (rolesList.Count == 0)
        {
            rolesList.Add("Student");
        }

        // 2. Portal & Sub-domain Segregation Check:
        if (IsAdminOrStaffPortal(portal))
        {
            var hasAdminOrStaffRole = rolesList.Any(IsAdminOrStaffRole);
            if (!hasAdminOrStaffRole)
            {
                throw new ForbiddenException("Access denied. The administrative portal is restricted to Staff and Administrative personnel only.");
            }
        }

        // 3. Aggregate all effective permissions
        var permissionsList = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var roleIds = userWithDetails.UserRoles.Select(ur => ur.RoleId).ToList();

        if (roleIds.Count > 0)
        {
            var rolePolicies = await _context.RolePolicies
                .Include(rp => rp.Policy)
                .Where(rp => roleIds.Contains(rp.RoleId))
                .ToListAsync(cancellationToken);

            foreach (var rp in rolePolicies)
            {
                if (rp.Policy != null && !string.IsNullOrWhiteSpace(rp.Policy.PolicyName))
                {
                    permissionsList.Add(rp.Policy.PolicyName);
                }
            }
        }

        foreach (var up in userWithDetails.UserPolicies)
        {
            if (up.Policy != null && up.IsGranted && !string.IsNullOrWhiteSpace(up.Policy.PolicyName))
            {
                permissionsList.Add(up.Policy.PolicyName);
            }
        }

        // 4. Create ActiveSession
        var activeSession = new ActiveSession
        {
            UserId = user.UserId,
            DeviceName = string.IsNullOrWhiteSpace(deviceName) ? "Unknown Device" : deviceName,
            DeviceType = string.IsNullOrWhiteSpace(deviceType) ? "Web Browser" : deviceType,
            UserAgent = string.IsNullOrWhiteSpace(deviceName) ? "Unknown User Agent" : deviceName,
            IpAddress = string.IsNullOrWhiteSpace(ipAddress) ? "127.0.0.1" : ipAddress,
            LoginAt = DateTime.UtcNow,
            LastActivityAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtTokenGenerator.GetRefreshTokenExpirationDays()),
            RevokedAt = null,
            RevokedReason = null
        };

        await _context.ActiveSessions.AddAsync(activeSession, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        // 5. Create RefreshToken (SHA-256 binary hash stored in DB)
        var refreshTokenString = _jwtTokenGenerator.GenerateRefreshToken();
        var tokenHash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(refreshTokenString));
        var refreshToken = new RefreshToken
        {
            UserId = user.UserId,
            TokenHash = tokenHash,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtTokenGenerator.GetRefreshTokenExpirationDays()),
            RevokedAt = null
        };
        await _context.RefreshTokens.AddAsync(refreshToken, cancellationToken);

        // 6. Update User LastLoginAt & Reset FailedLoginCount
        user.LastLoginAt = DateTime.UtcNow;
        user.FailedLoginCount = 0;
        await _context.SaveChangesAsync(cancellationToken);

        // 7. Generate Access Token
        var accessToken = _jwtTokenGenerator.GenerateAccessToken(user, activeSession.SessionId.ToString(), rolesList, permissionsList);
        var primaryRole = rolesList.First();

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshTokenString,
            TokenType = "Bearer",
            ExpiresIn = _jwtTokenGenerator.GetAccessTokenExpirationMinutes() * 60,
            SessionId = activeSession.SessionId.ToString(),
            User = new AuthUserDto
            {
                UserId = user.UserId,
                Email = user.Email,
                FullName = user.FullName,
                Status = user.Status,
                EmailVerified = user.EmailVerified,
                Role = primaryRole,
                Roles = rolesList.ToList(),
                Permissions = permissionsList.ToList()
            }
        };
    }

    private static bool IsAdminOrStaffPortal(string? portal)
    {
        if (string.IsNullOrWhiteSpace(portal)) return false;
        var p = portal.Trim().ToLowerInvariant();
        return p == "admin" || 
               p == "staff" || 
               p.StartsWith("admin.") || 
               p.StartsWith("staff.") || 
               p.Contains("admin-portal") || 
               p.Contains("staff-portal");
    }

    private static bool IsAdminOrStaffRole(string roleName)
    {
        var adminStaffRoles = new[] { "Admin", "SuperAdmin", "Staff", "Officer", "Moderator", "Manager", "SystemAdmin", "SchoolRep" };
        return adminStaffRoles.Any(r => string.Equals(r, roleName, StringComparison.OrdinalIgnoreCase));
    }
}
