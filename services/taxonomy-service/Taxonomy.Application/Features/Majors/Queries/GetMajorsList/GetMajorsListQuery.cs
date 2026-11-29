using MediatR;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Majors;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorsList;

// Query lấy danh sách ngành học phân trang kèm tìm kiếm và lọc trạng thái hoạt động
public record GetMajorsListQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? SearchTerm = null,
    bool? IsActive = null
) : IRequest<PagedResult<MajorDto>>;
