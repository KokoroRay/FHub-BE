using MediatR;
using Identity.Application.DTOs.Users;

namespace Identity.Application.Features.Commands.Users.AssignUserRole;

// Lệnh gán thêm vai trò cho một người dùng.
public record AssignUserRoleCommand(
    long TargetUserId,
    string RoleCode,
    string? StudentCode = null
) : IRequest<UserRolesResultDto>;
