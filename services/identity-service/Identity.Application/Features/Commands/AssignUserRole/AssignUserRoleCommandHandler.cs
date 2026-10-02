using MediatR;
using Identity.Application.DTOs.Users;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.AssignUserRole;

public class AssignUserRoleCommandHandler : IRequestHandler<AssignUserRoleCommand, UserRolesResultDto>
{
    private readonly IUserRepository _userRepository;

    public AssignUserRoleCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserRolesResultDto> Handle(AssignUserRoleCommand request, CancellationToken cancellationToken)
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

        await _userRepository.AssignRoleAsync(user.UserId, normalizedRole, cancellationToken);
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
