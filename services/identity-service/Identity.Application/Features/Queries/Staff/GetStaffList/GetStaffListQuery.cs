using MediatR;
using Identity.Application.DTOs.Common;
using Identity.Application.DTOs.Staff;
using Identity.Application.Interfaces;

namespace Identity.Application.Features.Queries.Staff.GetStaffList;

// Truy vấn danh sách nhân sự có lọc theo từ khóa, vai trò, cơ sở, trạng thái và phân trang.
public record GetStaffListQuery(
    string? Search = null,
    string? Role = null,
    string? Campus = null,
    string? Status = null,
    bool? IsActive = null,
    int PageNumber = 1,
    int PageSize = 20
) : IRequest<PagedResult<StaffSummaryDto>>;

// Handler chuẩn hóa tham số phân trang và truy vấn danh sách nhân sự.
public class GetStaffListQueryHandler : IRequestHandler<GetStaffListQuery, PagedResult<StaffSummaryDto>>
{
    private readonly IStaffRepository _staffRepository;

    public GetStaffListQueryHandler(IStaffRepository staffRepository)
    {
        _staffRepository = staffRepository;
    }

    public async Task<PagedResult<StaffSummaryDto>> Handle(GetStaffListQuery request, CancellationToken cancellationToken)
    {
        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 20 : (request.PageSize > 100 ? 100 : request.PageSize);

        var (items, totalCount) = await _staffRepository.GetStaffPagedAsync(
            request.Search,
            request.Role,
            request.Campus,
            request.Status,
            request.IsActive,
            pageNumber,
            pageSize,
            cancellationToken
        );

        return PagedResult<StaffSummaryDto>.Create(items, totalCount, pageNumber, pageSize);
    }
}
