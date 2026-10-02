using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.GovernanceAccounts;
using Governance.Application.Features.Commands.GovernanceAccounts;
using Governance.Application.Features.Queries.GovernanceAccounts;

namespace Governance.API.Controllers;

/// <summary>
/// Admin endpoints for managing user governance accounts.
/// All operations require the Admin role.
/// </summary>
[ApiController]
[Route("api/governance-accounts")]
[Authorize(Roles = "Admin")]
[Produces("application/json")]
public sealed class GovernanceAccountsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<GovernanceAccountsController> _logger;

    public GovernanceAccountsController(IMediator mediator, ILogger<GovernanceAccountsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Returns a paginated list of governance accounts.
    /// Supports filtering by governance role and active status.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<GovernanceAccountDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetList(
        [FromQuery] string? governanceRole,
        [FromQuery] bool? isActive,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetGovernanceAccountsListQuery(governanceRole, isActive, pageNumber, pageSize),
            cancellationToken);

        return Ok(ApiResponse<PagedResult<GovernanceAccountDto>>.Ok(result,
            $"Retrieved {result.TotalCount} governance account(s)."));
    }

    /// <summary>
    /// Returns the full detail of a single governance account,
    /// including its action history and verification requests.
    /// </summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<GovernanceAccountDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetById(
        long id,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetGovernanceAccountByIdQuery(id), cancellationToken);
        return Ok(ApiResponse<GovernanceAccountDetailDto>.Ok(result));
    }

    /// <summary>
    /// Applies a governance action (SUSPEND | MUTE | WARN) to a target account.
    /// SUSPEND also deactivates the account immediately.
    /// </summary>
    /// <param name="id">GovernanceAccountId of the target account.</param>
    /// <param name="request">Action details including type, reason, and optional expiry.</param>
    [HttpPost("{id:long}/actions")]
    [ProducesResponseType(typeof(ApiResponse<GovernanceActionDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ApplyAction(
        long id,
        [FromBody] CreateGovernanceActionRequest request,
        CancellationToken cancellationToken = default)
    {
        // PerformedByAccountId would normally come from the JWT claim.
        // For now we read it from a custom header (X-Governance-Account-Id) for testability.
        // In production, replace this with HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier).
        if (!HttpContext.Request.Headers.TryGetValue("X-Governance-Account-Id", out var adminIdHeader)
            || !long.TryParse(adminIdHeader, out var performedByAccountId))
        {
            return BadRequest(new { type = "BadRequest", title = "Missing X-Governance-Account-Id header.", status = 400 });
        }

        var command = new CreateGovernanceActionCommand(
            TargetAccountId: id,
            PerformedByAccountId: performedByAccountId,
            ActionType: request.ActionType,
            Reason: request.Reason,
            ExpiresAt: request.ExpiresAt);

        var result = await _mediator.Send(command, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id },
            ApiResponse<GovernanceActionDto>.Created(result, $"Governance action '{request.ActionType}' applied successfully."));
    }

    /// <summary>
    /// Updates the governance role of a target account (e.g. promoting to COMMUNITYMODERATOR or ADMIN).
    /// </summary>
    [HttpPut("{id:long}/role")]
    [ProducesResponseType(typeof(ApiResponse<GovernanceAccountDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateRole(
        long id,
        [FromBody] UpdateGovernanceRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        var performerId = 1L;
        if (HttpContext.Request.Headers.TryGetValue("X-Governance-Account-Id", out var adminIdHeader)
            && long.TryParse(adminIdHeader, out var parsedId))
        {
            performerId = parsedId;
        }

        var command = new UpdateGovernanceAccountRoleCommand(id, request.GovernanceRole, performerId);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<GovernanceAccountDto>.Ok(result, $"Account role updated to '{result.GovernanceRole}'."));
    }

    /// <summary>
    /// Permanently deactivates a governance account and records a WIPE_DATA audit entry.
    /// This is a soft-wipe — downstream services handle actual data erasure via events.
    /// </summary>
    /// <param name="id">GovernanceAccountId of the target account to wipe.</param>
    /// <param name="request">Wipe request body containing mandatory reason.</param>
    [HttpDelete("{id:long}/wipe")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> WipeAccount(
        long id,
        [FromBody] WipeUserAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!HttpContext.Request.Headers.TryGetValue("X-Governance-Account-Id", out var adminIdHeader)
            || !long.TryParse(adminIdHeader, out var performedByAccountId))
        {
            return BadRequest(new { type = "BadRequest", title = "Missing X-Governance-Account-Id header.", status = 400 });
        }

        await _mediator.Send(
            new WipeUserAccountCommand(id, performedByAccountId, request.Reason),
            cancellationToken);

        return Ok(ApiResponse.Ok($"Account '{id}' has been wiped and deactivated successfully."));
    }
}
