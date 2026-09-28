using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using Taxonomy.Application.DTOs.CourseNodes;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.Commands.CourseNodes;

/// <summary>
/// Handles <see cref="CreateCourseNodeCommand"/>.
/// Validates uniqueness of CourseCode, creates the entity, and returns a summary DTO.
/// </summary>
public sealed class CreateCourseNodeCommandHandler : IRequestHandler<CreateCourseNodeCommand, CourseNodeDto>
{
    private readonly ICourseNodeRepository _repository;
    private readonly IMapper _mapper;
    private readonly ILogger<CreateCourseNodeCommandHandler> _logger;

    public CreateCourseNodeCommandHandler(
        ICourseNodeRepository repository,
        IMapper mapper,
        ILogger<CreateCourseNodeCommandHandler> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<CourseNodeDto> Handle(
        CreateCourseNodeCommand request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Creating CourseNode with CourseCode '{CourseCode}'", request.CourseCode);

        // Business rule: CourseCode must be unique
        var exists = await _repository.ExistsByCourseCodeAsync(
            request.CourseCode.Trim().ToUpperInvariant(), cancellationToken);

        if (exists)
        {
            _logger.LogWarning(
                "Duplicate CourseCode detected: '{CourseCode}'", request.CourseCode);
            throw new CourseCodeAlreadyExistsException(request.CourseCode);
        }

        var courseNode = new CourseNode
        {
            CourseCode = request.CourseCode.Trim().ToUpperInvariant(),
            CourseName = request.CourseName.Trim(),
            Description = request.Description?.Trim(),
            CreditCount = request.CreditCount,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var created = await _repository.AddAsync(courseNode, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "CourseNode created successfully. Id={CourseNodeId}, Code={CourseCode}",
            created.CourseNodeId, created.CourseCode);

        return _mapper.Map<CourseNodeDto>(created);
    }
}
