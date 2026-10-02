using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.CourseNodes;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Queries.CourseNodes;

/// <summary>
/// Handles <see cref="GetCourseNodesListQuery"/>.
/// Delegates filtering and pagination to the repository, then projects to DTOs.
/// </summary>
public sealed class GetCourseNodesListQueryHandler
    : IRequestHandler<GetCourseNodesListQuery, PagedResult<CourseNodeDto>>
{
    private const int MaxPageSize = 100;

    private readonly ICourseNodeRepository _repository;
    private readonly IMapper _mapper;
    private readonly ILogger<GetCourseNodesListQueryHandler> _logger;

    public GetCourseNodesListQueryHandler(
        ICourseNodeRepository repository,
        IMapper mapper,
        ILogger<GetCourseNodesListQueryHandler> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<PagedResult<CourseNodeDto>> Handle(
        GetCourseNodesListQuery request,
        CancellationToken cancellationToken)
    {
        // Clamp page size to guard against excessively large requests
        var pageSize = Math.Min(Math.Max(request.PageSize, 1), MaxPageSize);
        var pageNumber = Math.Max(request.PageNumber, 1);

        _logger.LogDebug(
            "Listing CourseNodes. Search='{SearchTerm}', IsActive={IsActive}, Page={PageNumber}/{PageSize}",
            request.SearchTerm, request.IsActive, pageNumber, pageSize);

        var (items, totalCount) = await _repository.GetPagedAsync(
            request.SearchTerm?.Trim(),
            request.IsActive,
            pageNumber,
            pageSize,
            cancellationToken);

        var dtos = _mapper.Map<IReadOnlyList<CourseNodeDto>>(items);

        return PagedResult<CourseNodeDto>.Create(dtos, totalCount, pageNumber, pageSize);
    }
}
