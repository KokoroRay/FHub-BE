using MediatR;
using Taxonomy.Application.DTOs;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorsList;

public record GetMajorsListQuery : IRequest<PagedResult<MajorDto>>
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public string? SearchTerm { get; init; }
    public bool? IsActive { get; init; }
}
