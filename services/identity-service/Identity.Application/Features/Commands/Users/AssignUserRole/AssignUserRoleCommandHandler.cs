using MediatR;
using Identity.Application.DTOs.Users;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Commands.Users.AssignUserRole;

// Handler xử lý gán vai trò cho người dùng và trả về danh sách vai trò trực tiếp/hiệu lực mới.
public class AssignUserRoleCommandHandler : IRequestHandler<AssignUserRoleCommand, UserRolesResultDto>
{
    private readonly IUserRepository _userRepository;

    public AssignUserRoleCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserRolesResultDto> Handle(AssignUserRoleCommand request, CancellationToken cancellationToken)
    {
        // Kiểm tra UserId và chuẩn hóa mã vai trò hợp lệ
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

        // Tìm tài khoản mục tiêu
        var user = await _userRepository.GetByIdAsync(request.TargetUserId, cancellationToken);
        if (user == null)
        {
            throw new NotFoundException(nameof(User), request.TargetUserId);
        }

        // Nếu duyệt xác minh sinh viên kèm mã SV hợp lệ thì cập nhật mã SV cho tài khoản
        if (!string.IsNullOrWhiteSpace(request.StudentCode))
        {
            user.StudentCode = request.StudentCode.Trim().ToUpperInvariant();
        }

        // Gán vai trò mới và lưu vào DB
        await _userRepository.AssignRoleAsync(user.UserId, normalizedRole, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        // Lấy lại danh sách vai trò trực tiếp và suy diễn vai trò hiệu lực
        var directRoles = await _userRepository.GetRolesByUserIdAsync(user.UserId, cancellationToken);
        var effectiveRoles = RoleConstants.ResolveEffectiveRoles(directRoles).ToList();

        return new UserRolesResultDto
        {
            UserId = user.UserId,
            Email = user.Email,
            StudentCode = user.StudentCode,
            AcademicStatus = user.AcademicStatus,
            IsExternal = user.IsExternal(),
            DirectRoles = directRoles,
            EffectiveRoles = effectiveRoles
        };
    }
}
