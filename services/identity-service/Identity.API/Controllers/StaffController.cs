using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Identity.Application.DTOs.Common;
using Identity.Application.DTOs.Staff;
using Identity.Application.Features.Commands.Staff.CreateStaff;
using Identity.Application.Features.Commands.Staff.DeleteStaff;
using Identity.Application.Features.Commands.Staff.UpdateStaff;
using Identity.Application.Features.Commands.Staff.UpdateStaffStatus;
using Identity.Application.Features.Queries.Staff.GetStaffById;
using Identity.Application.Features.Queries.Staff.GetStaffList;

namespace Identity.API.Controllers;

/// <summary>
/// Admin Staff Account Management Controller (Identity Service).
/// Manages operation personnel accounts: School Representatives, Community Moderators, and Administrators.
/// </summary>
[ApiController]
[Route("api/staff")]
[Route("api/identity/staff")]
[Authorize(Roles = "Admin")]
[Produces("application/json")]
public class StaffController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<StaffController> _logger;

    public StaffController(IMediator mediator, ILogger<StaffController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// 1. View Staff List with pagination, search, and filtering by role, campus, and account status.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<StaffSummaryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<PagedResult<StaffSummaryDto>>>> GetStaffList(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] string? campus,
        [FromQuery] string? status,
        [FromQuery] bool? isActive,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetStaffListQuery(search, role, campus, status, isActive, pageNumber, pageSize);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<StaffSummaryDto>>.Ok(result, $"Retrieved {result.Items.Count} staff member(s)."));
    }

    /// <summary>
    /// 2. View Staff Detail by ID (includes role, department, campus, security metadata, and status history).
    /// </summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<StaffDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<StaffDetailDto>>> GetStaffById(
        long id,
        CancellationToken cancellationToken = default)
    {
        var query = new GetStaffByIdQuery(id);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<StaffDetailDto>.Ok(result, $"Retrieved staff member {id}."));
    }

    /// <summary>
    /// 3. Create a new Staff account (SchoolRepresentative, CommunityModerator, Admin, Staff).
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<StaffResultDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<StaffResultDto>>> CreateStaff(
        [FromBody] CreateStaffRequest request,
        CancellationToken cancellationToken)
    {
        long? adminId = GetCurrentAdminId();

        var command = new CreateStaffCommand(
            Email: request.Email,
            FullName: request.FullName,
            StaffCode: request.StaffCode,
            Role: request.Role ?? request.RoleCode,
            Department: request.Department,
            Campus: request.Campus,
            Password: request.Password,
            AdminActorId: adminId
        );

        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetStaffById), new { id = result.StaffId }, ApiResponse<StaffResultDto>.Created(result, "Staff account created successfully."));
    }

    /// <summary>
    /// 4. Update Staff profile information (FullName, Department, Campus, Role).
    /// </summary>
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<StaffDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<StaffDetailDto>>> UpdateStaff(
        long id,
        [FromBody] UpdateStaffRequest request,
        CancellationToken cancellationToken)
    {
        long? adminId = GetCurrentAdminId();

        var command = new UpdateStaffCommand(
            StaffId: id,
            FullName: request.FullName,
            Department: request.Department,
            Campus: request.Campus,
            Role: request.Role ?? request.RoleCode,
            AdminActorId: adminId
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<StaffDetailDto>.Ok(result, $"Staff account {id} updated successfully."));
    }

    /// <summary>
    /// 5. Update Staff account status (ACTIVE, SUSPENDED, LOCKED).
    /// Revokes all active sessions when suspending or locking.
    /// </summary>
    [HttpPatch("{id:long}/status")]
    [ProducesResponseType(typeof(ApiResponse<StaffDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<StaffDetailDto>>> UpdateStatus(
        long id,
        [FromBody] UpdateStaffStatusRequest request,
        CancellationToken cancellationToken)
    {
        long? adminId = GetCurrentAdminId();

        var command = new UpdateStaffStatusCommand(
            TargetStaffId: id,
            NewStatus: request.NewStatus,
            Reason: request.Reason,
            AdminActorId: adminId
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<StaffDetailDto>.Ok(result, $"Staff account status updated to {result.AccountStatus}."));
    }

    /// <summary>
    /// 6. Soft Delete a Staff account (sets AccountStatus = DELETED, increments TokenVersion, revokes active sessions).
    /// </summary>
    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse>> DeleteStaff(
        long id,
        [FromBody] DeleteStaffRequest request,
        CancellationToken cancellationToken)
    {
        long? adminId = GetCurrentAdminId();

        var command = new DeleteStaffCommand(
            TargetStaffId: id,
            Reason: request.Reason,
            AdminActorId: adminId
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    private long? GetCurrentAdminId()
    {
        var subClaim = User.FindFirst("sub")?.Value 
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return long.TryParse(subClaim, out var parsedId) ? parsedId : null;
    }
}
