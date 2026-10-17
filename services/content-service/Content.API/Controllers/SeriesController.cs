using System.Security.Claims;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.Series;
using Content.Application.Features.Commands.Series;
using Content.Application.Features.Queries.Series;
using Content.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

/// <summary>
/// Series Management endpoints (Student role).
/// Students can create and manage their own series, and view published series from others.
/// </summary>
[ApiController]
[Route("api/content/series")]
[Authorize(Roles = "Student")]
[Produces("application/json")]
public sealed class SeriesController(IMediator mediator) : ControllerBase
{
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new SeriesException("UNAUTHORIZED", "A valid subject claim is required.");

    // ─── 1. Create Series ─────────────────────────────────────────────────────

    /// <summary>
    /// Create a new series in DRAFT status.
    /// Role: Student
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<SeriesDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create(
        [FromBody] CreateSeriesRequest request,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new CreateSeriesCommand(UserId, request), ct);
        return CreatedAtAction(nameof(GetById), new { id = result.SeriesId }, OkData(result));
    }

    // ─── 2. View Series List ──────────────────────────────────────────────────

    /// <summary>
    /// Returns a paginated list of series.
    /// mine=true → caller's own series (all statuses).
    /// mine=false → published series only.
    /// Role: Student
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<SeriesPage>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List(
        [FromQuery] bool    mine       = false,
        [FromQuery] string? search     = null,
        [FromQuery] int     pageNumber = 1,
        [FromQuery] int     pageSize   = 20,
        [FromQuery] string? sortBy     = null,
        CancellationToken ct = default)
    {
        var query = new GetSeriesListQuery(UserId, mine, search, pageNumber, pageSize, sortBy);
        var page  = await mediator.Send(query, ct);
        return Ok(OkData(page));
    }

    // ─── 3. View Series Detail ────────────────────────────────────────────────

    /// <summary>
    /// Returns the full detail of a series including ordered items.
    /// Non-authors can only view PUBLISHED series.
    /// Role: Student
    /// </summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<SeriesDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id, CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetSeriesDetailQuery(UserId, id), ct);
        return Ok(OkData(result));
    }

    // ─── 4. Update Series Metadata ────────────────────────────────────────────

    /// <summary>
    /// Update series metadata (title, description, cover, status).
    /// Only the author can update.
    /// Role: Student (own series only)
    /// </summary>
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<SeriesDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateSeriesRequest request,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new UpdateSeriesCommand(UserId, id, request), ct);
        return Ok(OkData(result));
    }

    // ─── 5. Add Content to Series ─────────────────────────────────────────────

    /// <summary>
    /// Add an Article or Workflow item to a series.
    /// Body: { "contentType": "ARTICLE" | "WORKFLOW", "contentId": 123 }
    /// Role: Student (own series only)
    /// </summary>
    [HttpPost("{id:long}/items")]
    [ProducesResponseType(typeof(ApiResponse<SeriesDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddItem(
        long id,
        [FromBody] AddSeriesItemRequest request,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new AddSeriesItemCommand(UserId, id, request), ct);
        return CreatedAtAction(nameof(GetById), new { id }, OkData(result));
    }

    // ─── 6. Remove Content from Series ───────────────────────────────────────

    /// <summary>
    /// Remove a specific item from a series by its SeriesItemId.
    /// Role: Student (own series only)
    /// </summary>
    [HttpDelete("{id:long}/items/{itemId:long}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveItem(long id, long itemId, CancellationToken ct = default)
    {
        await mediator.Send(new RemoveSeriesItemCommand(UserId, id, itemId), ct);
        return Ok(new ApiResponse<object>(true, "Series item removed successfully.", null));
    }

    // ─── 7. Reorder Series Items ──────────────────────────────────────────────

    /// <summary>
    /// Atomically reorder all items in a series.
    /// Client sends the full list: [{ "seriesItemId": 1, "newPosition": 2 }, ...]
    /// Role: Student (own series only)
    /// </summary>
    [HttpPut("{id:long}/items/reorder")]
    [ProducesResponseType(typeof(ApiResponse<SeriesDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReorderItems(
        long id,
        [FromBody] ReorderSeriesItemsRequest request,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new ReorderSeriesItemsCommand(UserId, id, request), ct);
        return Ok(OkData(result));
    }

    // ─── 8. Delete Series ─────────────────────────────────────────────────────

    /// <summary>
    /// Soft-delete a series (only the author may delete).
    /// Role: Student (own series only)
    /// </summary>
    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct = default)
    {
        await mediator.Send(new DeleteSeriesCommand(UserId, id), ct);
        return Ok(new ApiResponse<object>(true, "Series deleted successfully.", null));
    }

    // ─── Helper ───────────────────────────────────────────────────────────────

    private static ApiResponse<T> OkData<T>(T data) =>
        new(true, "Request completed successfully.", data);
}
