using MediatR;
using Identity.Application.DTOs.Users;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Queries.Users.GetUserRoles;

// Truy vấn danh sách vai trò trực tiếp và vai trò hiệu lực của một người dùng.
public record GetUserRolesQuery(long TargetUserId) : IRequest<UserRolesResultDto>;

// Handler lấy vai trò trực tiếp từ DB và suy diễn các vai trò kế thừa cho người dùng.
public class GetUserRolesQueryHandler : IRequestHandler<GetUserRolesQuery, UserRolesResultDto>
{
    private readonly IUserRepository _userRepository;

    public GetUserRolesQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserRolesResultDto> Handle(GetUserRolesQuery request, CancellationToken cancellationToken)
    {
        if (request.TargetUserId <= 0)
        {
            throw new IdentityValidationException(nameof(request.TargetUserId), "Target user ID must be greater than 0.");
        }

        var user = await _userRepository.GetByIdAsync(request.TargetUserId, cancellationToken);
        if (user == null)
        {
            throw new NotFoundException(nameof(User), request.TargetUserId);
        }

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
