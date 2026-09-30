using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Verifications;
using Governance.Application.Features.Commands.Verifications;

namespace Governance.API.Controllers;

/// <summary>
/// Admin endpoints for processing manual account verification requests.
/// </summary>
[ApiController]
[Route("api/manual-verifications")]
[Authorize(Roles = "Admin")]
[Produces("application/json")]
public sealed class ManualVerificationsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<ManualVerificationsController> _logger;

    public ManualVerificationsController(IMediator mediator, ILogger<ManualVerificationsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Processes a manual account verification request — APPROVED or REJECTED.
    /// Can only process requests that are currently PENDING.
    /// </summary>
    /// <param name="id">ManualVerificationRequestId to process.</param>
    /// <param name="request">Processing details: new status and optional review note.</param>
    [HttpPut("{id:long}/process")]
    [ProducesResponseType(typeof(ApiResponse<ManualVerificationRequestDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Process(
        long id,
        [FromBody] ProcessVerificationRequest request,
        CancellationToken cancellationToken = default)
    {
        // Reviewer identity from the custom header (replace with JWT claim in production)
        if (!HttpContext.Request.Headers.TryGetValue("X-Governance-Account-Id", out var adminIdHeader)
            || !long.TryParse(adminIdHeader, out var reviewerAccountId))
        {
            return BadRequest(new { type = "BadRequest", title = "Missing X-Governance-Account-Id header.", status = 400 });
        }

        var command = new ProcessVerificationRequestCommand(
            ManualVerificationRequestId: id,
            ReviewerAccountId: reviewerAccountId,
            Status: request.Status,
            ReviewNote: request.ReviewNote);

        var result = await _mediator.Send(command, cancellationToken);

        return Ok(ApiResponse<ManualVerificationRequestDto>.Ok(result,
            $"Verification request '{id}' has been {result.Status.ToLower()} successfully."));
    }
}
