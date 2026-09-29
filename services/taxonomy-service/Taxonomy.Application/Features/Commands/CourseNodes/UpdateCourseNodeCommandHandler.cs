using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using Taxonomy.Application.DTOs.CourseNodes;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.Commands.CourseNodes;

/// <summary>
/// Handles <see cref="UpdateCourseNodeCommand"/>.
/// Updates only the mutable metadata fields; CourseCode is preserved unchanged.
/// </summary>
public sealed class UpdateCourseNodeCommandHandler : IRequestHandler<UpdateCourseNodeCommand, CourseNodeDto>
{
    private readonly ICourseNodeRepository _repository;
    private readonly IMapper _mapper;
    private readonly ILogger<UpdateCourseNodeCommandHandler> _logger;

    public UpdateCourseNodeCommandHandler(
        ICourseNodeRepository repository,
        IMapper mapper,
        ILogger<UpdateCourseNodeCommandHandler> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<CourseNodeDto> Handle(
        UpdateCourseNodeCommand request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Updating CourseNode Id={CourseNodeId}", request.CourseNodeId);

        var courseNode = await _repository.GetByIdAsync(request.CourseNodeId, cancellationToken)
            ?? throw new CourseNodeNotFoundException(request.CourseNodeId);

        // Apply mutable field updates
        courseNode.CourseName = request.CourseName.Trim();
        courseNode.Description = request.Description?.Trim();
        courseNode.CreditCount = request.CreditCount;
        courseNode.IsActive = request.IsActive;
        // UpdatedAt is maintained by the PostgreSQL trigger — no manual set needed

        await _repository.UpdateAsync(courseNode, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        // Re-fetch to get DB-generated UpdatedAt from trigger
        var updated = await _repository.GetByIdAsync(request.CourseNodeId, cancellationToken)
            ?? throw new CourseNodeNotFoundException(request.CourseNodeId);

        _logger.LogInformation(
            "CourseNode Id={CourseNodeId} updated successfully.", request.CourseNodeId);

        return _mapper.Map<CourseNodeDto>(updated);
    }
}
