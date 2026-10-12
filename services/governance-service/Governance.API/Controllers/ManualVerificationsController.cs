using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Verifications;
using Governance.Application.Features.Commands.Verifications;
using System.Security.Claims;

namespace Governance.API.Controllers;

/// <summary>
/// Endpoints quản lý yêu cầu xác minh tài khoản thủ công.
/// - Student: nộp yêu cầu (POST /)
/// - Admin: duyệt/từ chối yêu cầu (PUT /{id}/process)
/// </summary>
[ApiController]
[Route("api/manual-verifications")]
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

    // ══════════════════════════════════════════════════════════════════════════
    // POST /api/manual-verifications
    // Student: Nộp yêu cầu xác minh tài khoản
    // ══════════════════════════════════════════════════════════════════════════

    /// <summary>Student nộp yêu cầu xác minh tài khoản thủ công.</summary>
    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<ManualVerificationRequestDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Submit(
        [FromBody] SubmitVerificationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!long.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var requesterUserId))
        {
            return BadRequest(new { type = "BadRequest", title = "Invalid user ID claim.", status = 400 });
        }

        var command = new SubmitVerificationRequestCommand(
            RequesterUserId: requesterUserId,
            VerificationType: request.VerificationType,
            StudentCode: request.StudentCode,
            EvidenceUrl: request.EvidenceUrl,
            RequestReason: request.RequestReason);

        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(Submit),
            ApiResponse<ManualVerificationRequestDto>.Ok(result,
                "Verification request submitted successfully. Please wait for admin review."));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // PUT /api/manual-verifications/{id}/process
    // Admin: Duyệt hoặc từ chối yêu cầu
    // ══════════════════════════════════════════════════════════════════════════

    /// <summary>Admin duyệt hoặc từ chối yêu cầu. Chỉ xử lý yêu cầu PENDING.</summary>
    [HttpPut("{id:long}/process")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator")]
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
        var subClaim = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        long reviewerAccountId;
        if (!long.TryParse(subClaim, out reviewerAccountId) || reviewerAccountId <= 0)
        {
            if (!HttpContext.Request.Headers.TryGetValue("X-Governance-Account-Id", out var adminIdHeader)
                || !long.TryParse(adminIdHeader, out reviewerAccountId) || reviewerAccountId <= 0)
            {
                return BadRequest(new { type = "BadRequest", title = "Unable to determine reviewer account identity.", status = 400 });
            }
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

/// <summary>Request body để Student nộp yêu cầu xác minh.</summary>
public sealed record SubmitVerificationRequest(
    string VerificationType,
    string? StudentCode,
    string? EvidenceUrl,
    string? RequestReason
);
