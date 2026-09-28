using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.CourseNodes;
using Taxonomy.Application.Features.Commands.CourseNodes;
using Taxonomy.Application.Features.Queries.CourseNodes;

namespace Taxonomy.API.Controllers;

/// <summary>
/// Admin endpoints for managing CourseNode taxonomy entries.
/// All operations require the Admin role.
/// </summary>
[ApiController]
[Route("api/course-nodes")]
[Authorize(Roles = "Admin")]
[Produces("application/json")]
public sealed class CourseNodesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<CourseNodesController> _logger;

    public CourseNodesController(IMediator mediator, ILogger<CourseNodesController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Returns a paginated list of CourseNodes.
    /// Supports filtering by active status and free-text search on code/name.
    /// </summary>
    /// <param name="search">Optional search term (matches CourseCode or CourseName).</param>
    /// <param name="isActive">Optional boolean filter. Omit to return all statuses.</param>
    /// <param name="pageNumber">Page number (1-based). Defaults to 1.</param>
    /// <param name="pageSize">Items per page (1-100). Defaults to 20.</param>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CourseNodeDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetList(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetCourseNodesListQuery(search, isActive, pageNumber, pageSize),
            cancellationToken);

        return Ok(ApiResponse<PagedResult<CourseNodeDto>>.Ok(result,
            $"Retrieved {result.TotalCount} course node(s)."));
    }

    /// <summary>
    /// Returns the full detail of a single CourseNode including tag, curriculum, and follower counts.
    /// </summary>
    /// <param name="id">Primary key of the CourseNode.</param>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<CourseNodeDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetById(
        long id,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetCourseNodeByIdQuery(id), cancellationToken);
        return Ok(ApiResponse<CourseNodeDetailDto>.Ok(result));
    }

    /// <summary>
    /// Creates a new CourseNode. CourseCode must be unique.
    /// </summary>
    /// <param name="request">Course node creation payload.</param>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CourseNodeDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody] CreateCourseNodeRequest request,
        CancellationToken cancellationToken = default)
    {
        var command = new CreateCourseNodeCommand(
            request.CourseCode,
            request.CourseName,
            request.Description,
            request.CreditCount,
            request.IsActive);

        var result = await _mediator.Send(command, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.CourseNodeId },
            ApiResponse<CourseNodeDto>.Created(result, "Course node created successfully."));
    }

    /// <summary>
    /// Updates the metadata of an existing CourseNode.
    /// CourseCode is immutable and cannot be changed through this endpoint.
    /// </summary>
    /// <param name="id">Primary key of the CourseNode to update.</param>
    /// <param name="request">Updated metadata payload.</param>
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<CourseNodeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateCourseNodeRequest request,
        CancellationToken cancellationToken = default)
    {
        var command = new UpdateCourseNodeCommand(
            id,
            request.CourseName,
            request.Description,
            request.CreditCount,
            request.IsActive);

        var result = await _mediator.Send(command, cancellationToken);

        return Ok(ApiResponse<CourseNodeDto>.Ok(result, "Course node updated successfully."));
    }

    /// <summary>
    /// Soft-deletes a CourseNode by setting IsActive = false.
    /// The record is preserved in the database for referential integrity.
    /// </summary>
    /// <param name="id">Primary key of the CourseNode to deactivate.</param>
    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(
        long id,
        CancellationToken cancellationToken = default)
    {
        await _mediator.Send(new DeleteCourseNodeCommand(id), cancellationToken);
        return Ok(ApiResponse.Ok("Course node deactivated successfully."));
    }
}
