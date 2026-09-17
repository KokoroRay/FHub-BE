using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Auth.Commands.LoginWithCredentials;

public record LoginWithCredentialsCommand(LoginRequest Request) : IRequest<AuthResponseDto>;

public class LoginWithCredentialsCommandHandler : IRequestHandler<LoginWithCredentialsCommand, AuthResponseDto>
{
    private readonly IIdentityDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuthTokenService _authTokenService;

    public LoginWithCredentialsCommandHandler(
        IIdentityDbContext context,
        IPasswordHasher passwordHasher,
        IAuthTokenService authTokenService)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _authTokenService = authTokenService;
    }

    public async Task<AuthResponseDto> Handle(LoginWithCredentialsCommand command, CancellationToken cancellationToken)
    {
        var req = command.Request;
        var normalizedEmail = req.Email.Trim().ToLowerInvariant();

        // 1. Query user by email
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken);

        // Anti-enumeration check: Always return uniform "Invalid email or password" error
        if (user == null || string.IsNullOrEmpty(user.PasswordHash))
        {
            throw new InvalidCredentialException("Invalid email or password.");
        }

        // Account Lockout check
        if (user.LockoutUntil.HasValue && user.LockoutUntil.Value > DateTime.UtcNow)
        {
            throw new ForbiddenException("Account is temporarily locked due to multiple failed login attempts. Please try again later.");
        }

        // 2. Verify password with BCrypt
        var isValidPassword = _passwordHasher.VerifyPassword(req.Password, user.PasswordHash);
        if (!isValidPassword)
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= 5)
            {
                user.LockoutUntil = DateTime.UtcNow.AddMinutes(15);
            }
            await _context.SaveChangesAsync(cancellationToken);
            throw new InvalidCredentialException("Invalid email or password.");
        }

        // 3. Status Guard: Check if user is suspended or deactivated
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
