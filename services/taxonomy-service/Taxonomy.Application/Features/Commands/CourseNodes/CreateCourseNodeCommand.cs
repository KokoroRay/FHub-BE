using MediatR;
using Taxonomy.Application.DTOs.CourseNodes;

namespace Taxonomy.Application.Features.Commands.CourseNodes;

/// <summary>
/// Command to create a new CourseNode. Validated by <see cref="Validators.CourseNodes.CreateCourseNodeValidator"/>.
/// </summary>
/// <param name="CourseCode">Unique course identifier code (e.g., "PRN231").</param>
/// <param name="CourseName">Human-readable course name.</param>
/// <param name="Description">Optional course description.</param>
/// <param name="CreditCount">Optional credit count (1-20).</param>
/// <param name="IsActive">Initial active status. Defaults to true.</param>
public sealed record CreateCourseNodeCommand(
    string CourseCode,
    string CourseName,
    string? Description,
    short? CreditCount,
    bool IsActive = true
) : IRequest<CourseNodeDto>;
