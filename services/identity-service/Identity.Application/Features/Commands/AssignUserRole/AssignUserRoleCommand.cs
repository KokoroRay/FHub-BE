using MediatR;
using Identity.Application.DTOs.Users;

namespace Identity.Application.Features.Commands.AssignUserRole;

public record AssignUserRoleCommand(
    long TargetUserId,
    string RoleCode
) : IRequest<UserRolesResultDto>;
