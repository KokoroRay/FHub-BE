using MediatR;
using Taxonomy.Application.DTOs.Campuses;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Campuses.Queries.GetCampusList;

// Handler xử lý truy vấn danh sách cơ sở đào tạo có phân trang
public class GetCampusListQueryHandler : IRequestHandler<GetCampusListQuery, PagedResult<CampusDto>>
{
    private readonly ICampusRepository _campusRepository;

    public GetCampusListQueryHandler(ICampusRepository campusRepository)
    {
        _campusRepository = campusRepository;
    }

    public async Task<PagedResult<CampusDto>> Handle(GetCampusListQuery request, CancellationToken cancellationToken)
    {
        // Truy vấn danh sách cơ sở theo trang và bộ lọc từ repository
        var (items, totalCount) = await _campusRepository.GetPagedListAsync(
            request.PageNumber,
            request.PageSize,
            request.SearchTerm,
            request.IsActive,
            cancellationToken);

        // Ánh xạ danh sách entity sang CampusDto
        var dtos = items.Select(campus => new CampusDto
        {
            CampusId = campus.CampusId,
            CampusCode = campus.CampusCode,
            CampusName = campus.CampusName,
            Address = campus.Address,
            City = campus.City,
            Description = campus.Description,
            IsActive = campus.IsActive,
            CreatedAt = campus.CreatedAt,
            UpdatedAt = campus.UpdatedAt
        });

        return PagedResult<CampusDto>.Create(dtos.ToList(), totalCount, request.PageNumber, request.PageSize);
    }
}
