using System.Security.Claims;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.Workflows;
using Content.Application.Features.Commands.Workflows;
using Content.Application.Features.Queries.Workflows;
using Content.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

/// <summary>
/// Workflow Management endpoints (Student role).
/// Students can create, view, update, and delete their own workflow posts.
/// Viewing the list / detail of published workflows is available to all Students.
/// </summary>
[ApiController]
[Route("api/content/workflows")]
[Authorize(Roles = "Student,Alumni,SchoolRepresentative,CommunityModerator,Admin,Staff")]
[Produces("application/json")]
public sealed class WorkflowsController(IMediator mediator) : ControllerBase
{
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new WorkflowException("UNAUTHORIZED", "A valid subject claim is required.");

    // ─── 1. Create Workflow ──────────────────────────────────────────────────

    /// <summary>
    /// Create a new workflow post with at least one step.
    /// The workflow is created in DRAFT status.
    /// Role: Student
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<WorkflowDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody] CreateWorkflowRequest request,
        CancellationToken ct = default)
    {
        var command = new CreateWorkflowCommand(UserId, request);
        var result  = await mediator.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.WorkflowId }, OkData(result));
    }

    // ─── 2. View Workflows List ──────────────────────────────────────────────

    /// <summary>
    /// Returns a paginated list of workflows.
    /// When mine=true, returns the caller's own workflows (all statuses).
    /// Otherwise returns only PUBLISHED workflows.
    /// Role: Student
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<WorkflowPage>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List(
        [FromQuery] long?   courseId    = null,
        [FromQuery] string? search      = null,
        [FromQuery] bool    mine        = false,
        [FromQuery] int     pageNumber  = 1,
        [FromQuery] int     pageSize    = 20,
        [FromQuery] string? sortBy      = null,
        CancellationToken ct = default)
    {
        var query = new GetWorkflowsListQuery(UserId, courseId, search, mine, pageNumber, pageSize, sortBy);
        var page  = await mediator.Send(query, ct);
        return Ok(OkData(page));
    }

    // ─── 3. View Workflow Detail ─────────────────────────────────────────────

    /// <summary>
    /// Returns the full detail of a single workflow including all ordered steps and tags.
    /// Non-authors can only view PUBLISHED workflows.
    /// Role: Student
    /// </summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<WorkflowDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id, CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetWorkflowDetailQuery(UserId, id), ct);
        return Ok(OkData(result));
    }

    // ─── 4. Update Workflow ──────────────────────────────────────────────────

    /// <summary>
    /// Full update of a workflow post (only the original author may update).
    /// Sending a new steps array fully replaces the existing steps.
    /// Setting status to PUBLISHED will set PublishedAt if not already set.
    /// Role: Student (own workflows only)
    /// </summary>
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<WorkflowDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateWorkflowRequest request,
        CancellationToken ct = default)
    {
        var command = new UpdateWorkflowCommand(UserId, id, request);
        var result  = await mediator.Send(command, ct);
        return Ok(OkData(result));
    }

    // ─── 5. Delete Workflow ──────────────────────────────────────────────────

    /// <summary>
    /// Soft-deletes a workflow post (only the original author may delete).
    /// Role: Student (own workflows only)
    /// </summary>
    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct = default)
    {
        await mediator.Send(new DeleteWorkflowCommand(UserId, id), ct);
        return Ok(new ApiResponse<object>(true, "Workflow deleted successfully.", null));
    }

    // ─── Helper ──────────────────────────────────────────────────────────────

    private static ApiResponse<T> OkData<T>(T data) =>
        new(true, "Request completed successfully.", data);
}
