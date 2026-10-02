using MediatR;
using Identity.Application.DTOs.Users;

namespace Identity.Application.Features.Commands.RevokeUserRole;

public record RevokeUserRoleCommand(
    long TargetUserId,
    string RoleCode
) : IRequest<UserRolesResultDto>;
