using MediatR;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.CourseNodes;

namespace Taxonomy.Application.Features.Queries.CourseNodes;

/// <summary>
/// Query to retrieve a paginated, filtered list of CourseNodes.
/// </summary>
/// <param name="SearchTerm">Optional search term matched against CourseCode and CourseName (case-insensitive).</param>
/// <param name="IsActive">Optional filter by active status. Null returns all.</param>
/// <param name="PageNumber">1-based page number. Defaults to 1.</param>
/// <param name="PageSize">Items per page. Defaults to 20, max 100.</param>
public sealed record GetCourseNodesListQuery(
    string? SearchTerm,
    bool? IsActive,
    int PageNumber = 1,
    int PageSize = 20
) : IRequest<PagedResult<CourseNodeDto>>;
