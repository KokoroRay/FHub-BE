using MediatR;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Majors;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorsList;

/// <summary>
/// Query to retrieve a paginated list of Majors with optional search and active status filter.
/// </summary>
public record GetMajorsListQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? SearchTerm = null,
    bool? IsActive = null
) : IRequest<PagedResult<MajorDto>>;
