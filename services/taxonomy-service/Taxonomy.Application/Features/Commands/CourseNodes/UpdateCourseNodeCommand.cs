using MediatR;
using Taxonomy.Application.DTOs.CourseNodes;

namespace Taxonomy.Application.Features.Commands.CourseNodes;

/// <summary>
/// Command to update the metadata of an existing CourseNode.
/// Note: CourseCode is immutable and cannot be changed.
/// </summary>
public sealed record UpdateCourseNodeCommand(
    long CourseNodeId,
    string CourseName,
    string? Description,
    short? CreditCount,
    bool IsActive
) : IRequest<CourseNodeDto>;
