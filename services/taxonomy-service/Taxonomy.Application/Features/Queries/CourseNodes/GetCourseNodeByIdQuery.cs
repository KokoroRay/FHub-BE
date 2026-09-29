using MediatR;
using Taxonomy.Application.DTOs.CourseNodes;

namespace Taxonomy.Application.Features.Queries.CourseNodes;

/// <summary>
/// Query to retrieve a single CourseNode by its primary key.
/// Returns the detail DTO including tag, curriculum, and follower counts.
/// </summary>
/// <param name="CourseNodeId">Primary key of the CourseNode.</param>
public sealed record GetCourseNodeByIdQuery(long CourseNodeId) : IRequest<CourseNodeDetailDto>;
