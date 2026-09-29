using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using Taxonomy.Application.DTOs.CourseNodes;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.Queries.CourseNodes;

/// <summary>
/// Handles <see cref="GetCourseNodeByIdQuery"/>.
/// Loads the CourseNode with all related navigation data for the detail view.
/// </summary>
public sealed class GetCourseNodeByIdQueryHandler : IRequestHandler<GetCourseNodeByIdQuery, CourseNodeDetailDto>
{
    private readonly ICourseNodeRepository _repository;
    private readonly IMapper _mapper;
    private readonly ILogger<GetCourseNodeByIdQueryHandler> _logger;

    public GetCourseNodeByIdQueryHandler(
        ICourseNodeRepository repository,
        IMapper mapper,
        ILogger<GetCourseNodeByIdQueryHandler> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<CourseNodeDetailDto> Handle(
        GetCourseNodeByIdQuery request,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Fetching CourseNode Id={CourseNodeId}", request.CourseNodeId);

        var courseNode = await _repository.GetByIdWithDetailsAsync(request.CourseNodeId, cancellationToken)
            ?? throw new CourseNodeNotFoundException(request.CourseNodeId);

        return _mapper.Map<CourseNodeDetailDto>(courseNode);
    }
}
