using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Application.Features.Majors.Commands.CreateMajor;
using Taxonomy.Application.Features.Majors.Commands.DeleteMajor;
using Taxonomy.Application.Features.Majors.Commands.UpdateMajor;
using Taxonomy.Application.Features.Majors.Queries.GetMajorById;
using Taxonomy.Application.Features.Majors.Queries.GetMajorsList;

namespace Taxonomy.API.Controllers;

/// <summary>
/// Endpoints for Major Management (Taxonomy service).
/// Mutation endpoints (Create, Update, Delete) require the Admin role.
/// Query endpoints (GetList, GetById) are available to authenticated users.
/// </summary>
[ApiController]
[Route("api/majors")]
[Produces("application/json")]
public class MajorsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<MajorsController> _logger;

    public MajorsController(IMediator mediator, ILogger<MajorsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// 1. Create a new Major (Admin only).
    /// </summary>
    /// <param name="request">Major creation payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<MajorDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateMajorRequest request,
        CancellationToken cancellationToken = default)
    {
        var command = new CreateMajorCommand(
            request.MajorCode,
            request.MajorName,
            request.Description,
            request.IsActive
        );

        var result = await _mediator.Send(command, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.MajorId },
            ApiResponse<MajorDto>.Created(result, "Major created successfully."));
    }

    /// <summary>
    /// 2. View Majors List with pagination, search, and active status filter.
    /// </summary>
    /// <param name="search">Optional search term matching code or name.</param>
    /// <param name="isActive">Optional active status filter.</param>
    /// <param name="pageNumber">1-based page number (default 1).</param>
    /// <param name="pageSize">Page size between 1 and 100 (default 20).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<MajorDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetList(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetMajorsListQuery(
            PageNumber: pageNumber,
            PageSize: pageSize,
            SearchTerm: search,
            IsActive: isActive
        );

        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<MajorDto>>.Ok(result, $"Retrieved {result.TotalCount} major(s)."));
    }

    /// <summary>
    /// 3. View Major Detail by ID (includes linked campuses and curricula).
    /// </summary>
    /// <param name="id">Primary key of the Major.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<MajorDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        long id,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetMajorByIdQuery(id), cancellationToken);
        return Ok(ApiResponse<MajorDetailDto>.Ok(result, "Major details retrieved successfully."));
    }

    /// <summary>
    /// 4. Update an existing Major (Admin only).
    /// MajorCode is immutable.
    /// </summary>
    /// <param name="id">Primary key of the Major to update.</param>
    /// <param name="request">Update payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPut("{id:long}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<MajorDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateMajorRequest request,
        CancellationToken cancellationToken = default)
    {
        var command = new UpdateMajorCommand(
            id,
            request.MajorName,
            request.Description,
            request.IsActive
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<MajorDto>.Ok(result, "Major updated successfully."));
    }

    /// <summary>
    /// 5. Delete a Major by ID (Admin only).
    /// Verifies referential integrity: deletion is rejected with 409 Conflict if linked to campuses or curricula.
    /// </summary>
    /// <param name="id">Primary key of the Major to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        long id,
        CancellationToken cancellationToken = default)
    {
        await _mediator.Send(new DeleteMajorCommand(id), cancellationToken);
        return Ok(ApiResponse.Ok("Major deleted successfully."));
    }
}
