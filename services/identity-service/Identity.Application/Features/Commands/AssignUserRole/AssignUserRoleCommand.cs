using MediatR;
using Identity.Application.DTOs.Users;

namespace Identity.Application.Features.Commands.AssignUserRole;

// Lệnh gán thêm vai trò cho một người dùng.
public record AssignUserRoleCommand(
    long TargetUserId,
    string RoleCode
) : IRequest<UserRolesResultDto>;
