using MediatR;
using Identity.Application.DTOs.Common;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.ProcessLogoutSession;

public sealed record ProcessLogoutSessionCommand(
    long CurrentUserId,
    IEnumerable<string> CurrentUserRoles,
    long? SessionId = null,
    string? RefreshToken = null,
    bool LogoutAllDevices = false
) : IRequest<ApiResponse>;

public sealed class ProcessLogoutSessionCommandHandler : IRequestHandler<ProcessLogoutSessionCommand, ApiResponse>
{
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IUserRepository _userRepository;
    private readonly IStaffRepository? _staffRepository;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public ProcessLogoutSessionCommandHandler(
        IUserSessionRepository sessionRepository,
        IUserRepository userRepository,
        IJwtTokenGenerator jwtTokenGenerator,
        IStaffRepository? staffRepository = null)
    {
        _sessionRepository = sessionRepository;
        _userRepository = userRepository;
        _jwtTokenGenerator = jwtTokenGenerator;
        _staffRepository = staffRepository;
    }

    public async Task<ApiResponse> Handle(ProcessLogoutSessionCommand request, CancellationToken cancellationToken)
    {
        var staff = _staffRepository != null
            ? await _staffRepository.GetByIdAsync(request.CurrentUserId, cancellationToken)
            : null;

        var user = staff == null
            ? await _userRepository.GetByIdAsync(request.CurrentUserId, cancellationToken)
            : null;

        if (staff == null && user == null)
        {
            throw new NotFoundException("User/Staff", request.CurrentUserId);
        }

        var isStaff = staff != null;

        if (request.LogoutAllDevices)
        {
            if (isStaff)
            {
                var activeSessions = await _sessionRepository.GetActiveSessionsByStaffIdAsync(staff!.StaffId, cancellationToken);
                foreach (var s in activeSessions)
                {
                    s.Revoke(RevokeReasons.LogoutAllDevices);
                }

                staff.TokenVersion++;
                await _sessionRepository.SaveChangesAsync(cancellationToken);
                await _staffRepository!.SaveChangesAsync(cancellationToken);
            }
            else
            {
                var activeSessions = await _sessionRepository.GetActiveSessionsByUserIdAsync(user!.UserId, cancellationToken);
                foreach (var s in activeSessions)
                {
                    s.Revoke(RevokeReasons.LogoutAllDevices);
                }

                user.TokenVersion++;
                await _sessionRepository.SaveChangesAsync(cancellationToken);
                await _userRepository.SaveChangesAsync(cancellationToken);
            }

            return ApiResponse.Ok("Successfully logged out of all devices and active sessions.");
        }

        // Single session logout
        AccountSession? session = null;

        if (request.SessionId.HasValue && request.SessionId.Value > 0)
        {
            session = await _sessionRepository.GetByIdAsync(request.SessionId.Value, cancellationToken);
        }
        else if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var hash = _jwtTokenGenerator.HashToken(request.RefreshToken.Trim());
            session = await _sessionRepository.GetByRefreshTokenHashAsync(hash, cancellationToken);
        }

        if (session == null)
        {
            return ApiResponse.Ok("Session has already ended or does not exist.");
        }

        var isAdmin = request.CurrentUserRoles.Any(r => r.Equals(RoleConstants.Admin, StringComparison.OrdinalIgnoreCase));
        var ownsSession = isStaff
            ? session.StaffId == staff!.StaffId
            : session.UserId == user!.UserId;

        if (!ownsSession && !isAdmin)
        {
            throw new ForbiddenException("You do not have permission to revoke this session.");
        }

        if (session.RevokedAt != null)
        {
            return ApiResponse.Ok("Session was already revoked.");
        }

        var reason = isAdmin && !ownsSession
            ? RevokeReasons.AdminRevoked
            : RevokeReasons.UserLogout;

        session.Revoke(reason);
        await _sessionRepository.SaveChangesAsync(cancellationToken);

        return ApiResponse.Ok("Session successfully revoked.");
    }
}
