using MediatR;

namespace Taxonomy.Application.Features.Commands.CourseNodes;

/// <summary>
/// Command to soft-delete a CourseNode by setting IsActive = false.
/// Hard delete is intentionally avoided because CourseNode is logically
/// referenced by Content.StudyMaterials, Content.Questions, Content.Workflows,
/// Content.CourseReviews, and Taxonomy.CourseNodeTags.
/// </summary>
/// <param name="CourseNodeId">Primary key of the CourseNode to deactivate.</param>
public sealed record DeleteCourseNodeCommand(long CourseNodeId) : IRequest<Unit>;
