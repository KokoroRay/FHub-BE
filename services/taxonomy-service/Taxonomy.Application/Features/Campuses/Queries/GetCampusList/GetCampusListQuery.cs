using MediatR;
using Taxonomy.Application.DTOs.Campuses;
using Taxonomy.Application.DTOs.Common;

namespace Taxonomy.Application.Features.Campuses.Queries.GetCampusList;

// Query lấy danh sách cơ sở đào tạo có phân trang, tìm kiếm và lọc theo trạng thái hoạt động
public record GetCampusListQuery : IRequest<PagedResult<CampusDto>>
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public string? SearchTerm { get; init; }
    public bool? IsActive { get; init; }
}
