using MediatR;
using Identity.Application.DTOs.Users;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.RevokeUserRole;

public class RevokeUserRoleCommandHandler : IRequestHandler<RevokeUserRoleCommand, UserRolesResultDto>
{
    private readonly IUserRepository _userRepository;

    public RevokeUserRoleCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserRolesResultDto> Handle(RevokeUserRoleCommand request, CancellationToken cancellationToken)
    {
        if (request.TargetUserId <= 0)
        {
            throw new IdentityValidationException(nameof(request.TargetUserId), "Target user ID must be greater than 0.");
        }

        var normalizedRole = RoleConstants.NormalizeRole(request.RoleCode);
        if (string.IsNullOrWhiteSpace(normalizedRole))
        {
            throw new IdentityValidationException(nameof(request.RoleCode),
                $"Role '{request.RoleCode}' is invalid. Allowed roles: {string.Join(", ", RoleConstants.All)}");
        }

        var user = await _userRepository.GetByIdAsync(request.TargetUserId, cancellationToken);
        if (user == null)
        {
            throw new NotFoundException(nameof(User), request.TargetUserId);
        }

        var currentRoles = await _userRepository.GetRolesByUserIdAsync(user.UserId, cancellationToken);
        if (!currentRoles.Any(r => r.Equals(normalizedRole, StringComparison.OrdinalIgnoreCase)))
        {
            throw new NotFoundException($"User does not possess the active role '{normalizedRole}'.");
        }

        // Safety check 1: Don't lock out the entire system by removing the last remaining Admin
        if (normalizedRole.Equals(RoleConstants.Admin, StringComparison.OrdinalIgnoreCase))
        {
            var adminCount = await _userRepository.CountActiveAdminsAsync(cancellationToken);
            if (adminCount <= 1)
            {
                throw new ConflictException("Cannot revoke the system's last remaining active Administrator account.");
            }
        }

        // Safety check 2: Prevent leaving the user with zero roles when attempting to remove their only role (Student)
        if (currentRoles.Count == 1 && normalizedRole.Equals(RoleConstants.Student, StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException("Cannot revoke base 'Student' role when the account has no other active roles.");
        }

        await _userRepository.RevokeRoleAsync(user.UserId, normalizedRole, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        var directRoles = await _userRepository.GetRolesByUserIdAsync(user.UserId, cancellationToken);
        var effectiveRoles = RoleConstants.ResolveEffectiveRoles(directRoles).ToList();

        return new UserRolesResultDto
        {
            UserId = user.UserId,
            Email = user.Email,
            StudentCode = user.StudentCode,
            DirectRoles = directRoles,
            EffectiveRoles = effectiveRoles
        };
    }
}
