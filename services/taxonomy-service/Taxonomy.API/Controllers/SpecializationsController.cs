using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Specializations;
using Taxonomy.Application.Features.Specializations.Commands.CreateSpecialization;
using Taxonomy.Application.Features.Specializations.Commands.DeleteSpecialization;
using Taxonomy.Application.Features.Specializations.Commands.UpdateSpecialization;
using Taxonomy.Application.Features.Specializations.Queries.GetSpecializationById;
using Taxonomy.Application.Features.Specializations.Queries.GetSpecializationsList;

namespace Taxonomy.API.Controllers;

/// <summary>
/// Admin Specialization Management endpoints (Taxonomy Service).
/// Quản lý chuyên ngành đào tạo (trực thuộc ngành - Major).
/// </summary>
[ApiController]
[Route("api/specializations")]
[Produces("application/json")]
public class SpecializationsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<SpecializationsController> _logger;

    public SpecializationsController(IMediator mediator, ILogger<SpecializationsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// 1. View Specialization List with pagination, keyword search, and major/active status filters.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator,Student,Alumni,SchoolRepresentative")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<SpecializationDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetList(
        [FromQuery] string? search,
        [FromQuery] long? majorId,
        [FromQuery] bool? isActive,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetSpecializationsListQuery(
            PageNumber: pageNumber,
            PageSize: pageSize,
            SearchTerm: search,
            MajorId: majorId,
            IsActive: isActive
        );

        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<SpecializationDto>>.Ok(result, $"Retrieved {result.TotalCount} specialization(s)."));
    }

    /// <summary>
    /// 2. View Specialization Detail by ID (includes parent major info and linked curricula).
    /// </summary>
    [HttpGet("{id:long}")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator,Student,Alumni,SchoolRepresentative")]
    [ProducesResponseType(typeof(ApiResponse<SpecializationDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        long id,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetSpecializationByIdQuery(id), cancellationToken);
        return Ok(ApiResponse<SpecializationDetailDto>.Ok(result, "Specialization details retrieved successfully."));
    }

    /// <summary>
    /// 3. Create a new Specialization under a Major (Admin only).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<SpecializationDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateSpecializationRequest request,
        CancellationToken cancellationToken = default)
    {
        var staffId = GetCurrentUserId();
        var command = new CreateSpecializationCommand(
            MajorId: request.MajorId,
            SpecializationCode: request.SpecializationCode,
            SpecializationName: request.SpecializationName,
            Description: request.Description,
            IsActive: request.IsActive,
            AdminStaffId: staffId
        );

        var result = await _mediator.Send(command, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.SpecializationId },
            ApiResponse<SpecializationDto>.Created(result, "Specialization created successfully."));
    }

    /// <summary>
    /// 4. Update an existing Specialization (Admin only).
    /// </summary>
    [HttpPut("{id:long}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<SpecializationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateSpecializationRequest request,
        CancellationToken cancellationToken = default)
    {
        var staffId = GetCurrentUserId();
        var command = new UpdateSpecializationCommand(
            SpecializationId: id,
            SpecializationName: request.SpecializationName,
            Description: request.Description,
            IsActive: request.IsActive,
            AdminStaffId: staffId
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<SpecializationDto>.Ok(result, "Specialization updated successfully."));
    }

    /// <summary>
    /// 5. Delete a Specialization by ID (Admin only).
    /// Verifies referential integrity: deletion is rejected with 409 Conflict if linked to curricula.
    /// </summary>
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
        await _mediator.Send(new DeleteSpecializationCommand(id), cancellationToken);
        return Ok(ApiResponse.Ok("Specialization deleted successfully."));
    }

    private long? GetCurrentUserId()
    {
        var claimVal = User?.FindFirst("sub")?.Value 
            ?? User?.FindFirst("staff_id")?.Value 
            ?? User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return long.TryParse(claimVal, out var id) ? id : null;
    }
}
