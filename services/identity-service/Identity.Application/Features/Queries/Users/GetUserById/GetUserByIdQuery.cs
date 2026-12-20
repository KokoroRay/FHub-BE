using MediatR;
using Identity.Application.DTOs.Users;
using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Exceptions;

namespace Identity.Application.Features.Queries.Users.GetUserById;

// Truy vấn thông tin chi tiết của một người dùng theo UserId.
public record GetUserByIdQuery(long UserId) : IRequest<UserDetailDto>;

// Handler lấy chi tiết tài khoản người dùng cho màn hình quản trị.
public class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, UserDetailDto>
{
    private readonly IUserRepository _userRepository;

    public GetUserByIdQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserDetailDto> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        if (request.UserId <= 0)
            throw new IdentityValidationException(nameof(request.UserId), "User ID must be greater than 0.");

        var detail = await _userRepository.GetUserDetailAsync(request.UserId, cancellationToken);

        if (detail == null)
            throw new NotFoundException(nameof(User), request.UserId);

        return detail;
    }
}
