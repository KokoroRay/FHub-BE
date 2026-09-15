using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Auth.Commands.LoginWithGoogle;

public record LoginWithGoogleCommand(GoogleLoginRequest Request) : IRequest<AuthResponseDto>;

public class LoginWithGoogleCommandHandler : IRequestHandler<LoginWithGoogleCommand, AuthResponseDto>
{
    private readonly IIdentityDbContext _context;
    private readonly IGoogleAuthService _googleAuthService;
    private readonly IAuthTokenService _authTokenService;

    public LoginWithGoogleCommandHandler(
        IIdentityDbContext context,
        IGoogleAuthService googleAuthService,
        IAuthTokenService authTokenService)
    {
        _context = context;
        _googleAuthService = googleAuthService;
        _authTokenService = authTokenService;
    }

    public async Task<AuthResponseDto> Handle(LoginWithGoogleCommand command, CancellationToken cancellationToken)
    {
        var req = command.Request;

        // 1. Validate Google ID Token
        var googleUser = await _googleAuthService.ValidateIdTokenAsync(req.IdToken);

        // 2. Query user by GoogleId or Email
        var normalizedEmail = googleUser.Email.Trim().ToLowerInvariant();
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.GoogleId == googleUser.GoogleId || u.Email.ToLower() == normalizedEmail, cancellationToken);

        if (user == null)
        {
            // Auto-provision new User
            var studentRole = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleName.ToLower() == "student" || r.RoleName.ToLower() == "user", cancellationToken)
                ?? await _context.Roles.FirstOrDefaultAsync(cancellationToken);

            var defaultRoleId = studentRole?.RoleId ?? 1;

            user = new User
            {
                Email = normalizedEmail,
                NormalizedEmail = normalizedEmail.ToUpperInvariant(),
                FullName = string.IsNullOrWhiteSpace(googleUser.FullName) ? googleUser.Email.Split('@')[0] : googleUser.FullName,
                GoogleId = googleUser.GoogleId,
                EmailVerified = true,
                Status = "Active",
                CreatedAt = DateTime.UtcNow
            };

            if (studentRole != null)
            {
                user.UserRoles.Add(new UserRole
                {
                    RoleId = studentRole.RoleId,
                    AssignedAt = DateTime.UtcNow
                });
            }

            await _context.Users.AddAsync(user, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
        else
        {
            // Update GoogleId and EmailVerified if not set
            if (string.IsNullOrEmpty(user.GoogleId))
            {
                user.GoogleId = googleUser.GoogleId;
            }
            user.EmailVerified = true;
            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }

        // 3. Status Guard: Reject suspended or deleted users
        if (string.Equals(user.Status, "Suspended", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(user.Status, "Deleted", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(user.Status, "Banned", StringComparison.OrdinalIgnoreCase))
        {
            throw new ForbiddenException("Account is suspended or deactivated. Please contact support.");
        }

        // 4. Issue Tokens and Record Session with Portal validation
        var portal = !string.IsNullOrWhiteSpace(req.Portal) ? req.Portal : req.ClientDomain;
        return await _authTokenService.IssueTokensAndRecordSessionAsync(
            user,
            req.DeviceName,
            req.DeviceType,
            req.IpAddress,
            portal,
            cancellationToken);
    }
}
