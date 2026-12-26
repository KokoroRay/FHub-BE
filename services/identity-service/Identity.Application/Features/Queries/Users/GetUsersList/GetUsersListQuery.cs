using MediatR;
using Identity.Application.DTOs.Common;
using Identity.Application.DTOs.Users;
using Identity.Application.Interfaces;

namespace Identity.Application.Features.Queries.Users.GetUsersList;

// Truy vấn danh sách người dùng có lọc theo từ khóa, vai trò, cơ sở, trạng thái và phân trang.
public record GetUsersListQuery(
    string? Search = null,
    string? Role = null,
    string? Campus = null,
    string? Status = null,
    bool? IsActive = null,
    int PageNumber = 1,
    int PageSize = 20
) : IRequest<PagedResult<UserSummaryDto>>;

// Handler chuẩn hóa tham số phân trang và truy vấn danh sách người dùng.
public class GetUsersListQueryHandler : IRequestHandler<GetUsersListQuery, PagedResult<UserSummaryDto>>
{
    private readonly IUserRepository _userRepository;

    public GetUsersListQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<PagedResult<UserSummaryDto>> Handle(GetUsersListQuery request, CancellationToken cancellationToken)
    {
        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 20 : (request.PageSize > 100 ? 100 : request.PageSize);

        var (items, totalCount) = await _userRepository.GetUsersPagedAsync(
            request.Search,
            request.Role,
            request.Campus,
            request.Status,
            request.IsActive,
            pageNumber,
            pageSize,
            cancellationToken
        );

        return PagedResult<UserSummaryDto>.Create(items, totalCount, pageNumber, pageSize);
    }
}
