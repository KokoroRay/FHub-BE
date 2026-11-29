using MediatR;
using Identity.Application.DTOs.Users;

namespace Identity.Application.Features.Commands.RevokeUserRole;

// Lệnh thu hồi một vai trò đang hoạt động của người dùng.
public record RevokeUserRoleCommand(
    long TargetUserId,
    string RoleCode
) : IRequest<UserRolesResultDto>;
