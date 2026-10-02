using MediatR;
using Microsoft.Extensions.Logging;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.Commands.CourseNodes;

/// <summary>
/// Handles <see cref="DeleteCourseNodeCommand"/>.
/// Performs a soft delete by setting IsActive = false.
/// Throws <see cref="CourseNodeNotFoundException"/> when the node does not exist.
/// Throws <see cref="TaxonomyException"/> (409) when the node is already inactive.
/// </summary>
public sealed class DeleteCourseNodeCommandHandler : IRequestHandler<DeleteCourseNodeCommand, Unit>
{
    private readonly ICourseNodeRepository _repository;
    private readonly ILogger<DeleteCourseNodeCommandHandler> _logger;

    public DeleteCourseNodeCommandHandler(
        ICourseNodeRepository repository,
        ILogger<DeleteCourseNodeCommandHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Unit> Handle(
        DeleteCourseNodeCommand request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Soft-deleting CourseNode Id={CourseNodeId}", request.CourseNodeId);

        var courseNode = await _repository.GetByIdAsync(request.CourseNodeId, cancellationToken)
            ?? throw new CourseNodeNotFoundException(request.CourseNodeId);

        if (!courseNode.IsActive)
        {
            _logger.LogWarning(
                "CourseNode Id={CourseNodeId} is already inactive.", request.CourseNodeId);
            throw new CourseNodeAlreadyInactiveException(request.CourseNodeId);
        }

        courseNode.IsActive = false;

        await _repository.UpdateAsync(courseNode, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "CourseNode Id={CourseNodeId} deactivated (soft-deleted) successfully.", request.CourseNodeId);

        return Unit.Value;
    }
}
