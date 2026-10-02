using MediatR;
using Taxonomy.Application.DTOs;

namespace Taxonomy.Application.Features.Campuses.Queries.GetCampusList;

public record GetCampusListQuery : IRequest<PagedResult<CampusDto>>
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public string? SearchTerm { get; init; }
    public bool? IsActive { get; init; }
}
