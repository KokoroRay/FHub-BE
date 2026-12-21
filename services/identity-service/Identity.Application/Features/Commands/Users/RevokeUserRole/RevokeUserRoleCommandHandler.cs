using MediatR;
using Identity.Application.DTOs.Users;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.Users.RevokeUserRole;

// Handler xử lý thu hồi vai trò của người dùng kèm kiểm tra an toàn (không xóa Admin cuối cùng hoặc vai trò cơ bản duy nhất).
public class RevokeUserRoleCommandHandler : IRequestHandler<RevokeUserRoleCommand, UserRolesResultDto>
{
    private readonly IUserRepository _userRepository;

    public RevokeUserRoleCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserRolesResultDto> Handle(RevokeUserRoleCommand request, CancellationToken cancellationToken)
    {
        // Kiểm tra UserId và chuẩn hóa mã vai trò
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

        // Tìm tài khoản và kiểm tra người dùng có đang sở hữu vai trò này không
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

        // Kiểm tra an toàn 1: Không thu hồi quyền của Admin đang hoạt động cuối cùng trong hệ thống
        if (normalizedRole.Equals(RoleConstants.Admin, StringComparison.OrdinalIgnoreCase))
        {
            var adminCount = await _userRepository.CountActiveAdminsAsync(cancellationToken);
            if (adminCount <= 1)
            {
                throw new ConflictException("Cannot revoke the system's last remaining active Administrator account.");
            }
        }

        // Kiểm tra an toàn 2: Không thu hồi vai trò cơ bản Student nếu đây là vai trò duy nhất của người dùng
        if (currentRoles.Count == 1 && normalizedRole.Equals(RoleConstants.Student, StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException("Cannot revoke base 'Student' role when the account has no other active roles.");
        }

        // Thu hồi vai trò và lưu thay đổi
        await _userRepository.RevokeRoleAsync(user.UserId, normalizedRole, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        // Lấy lại danh sách vai trò trực tiếp và vai trò hiệu lực sau khi cập nhật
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
