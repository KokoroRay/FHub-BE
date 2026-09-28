using MediatR;
using Taxonomy.Application.DTOs;
using Taxonomy.Domain.Interfaces;

namespace Taxonomy.Application.Features.Campuses.Queries.GetCampusList;

public class GetCampusListQueryHandler : IRequestHandler<GetCampusListQuery, PagedResult<CampusDto>>
{
    private readonly ICampusRepository _campusRepository;

    public GetCampusListQueryHandler(ICampusRepository campusRepository)
    {
        _campusRepository = campusRepository;
    }

    public async Task<PagedResult<CampusDto>> Handle(GetCampusListQuery request, CancellationToken cancellationToken)
    {
        var (items, totalCount) = await _campusRepository.GetPagedListAsync(
            request.PageNumber,
            request.PageSize,
            request.SearchTerm,
            request.IsActive,
            cancellationToken);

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

        return new PagedResult<CampusDto>(dtos, totalCount, request.PageNumber, request.PageSize);
    }
}
