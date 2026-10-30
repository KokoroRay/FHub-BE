using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Moderation;
using Governance.Application.Features.Commands.Moderation;
using Governance.Application.Features.Queries.Moderation;
using Governance.Domain.Exceptions;

namespace Governance.API.Controllers;

/// <summary>
/// Community Content Moderation endpoints.
/// Accessible by both Admin and Community Moderator.
/// </summary>
[ApiController]
[Route("api/governance/moderation")]
[Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")]
[Produces("application/json")]
public sealed class ModerationController : ControllerBase
{
    private readonly IMediator _mediator;

    public ModerationController(IMediator mediator)
    {
        _mediator = mediator;
    }

    private long StaffId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new GovernanceException("UNAUTHORIZED: A valid subject claim is required.");

    /// <summary>
    /// 1. Lock a discussion (question comments).
    /// </summary>
    [HttpPut("discussions/{discussionId:long}/lock")]
    [ProducesResponseType(typeof(ApiResponse<ModerationActionResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> LockDiscussion(
        long discussionId,
        [FromBody] ModerationActionRequest? request,
        CancellationToken ct)
    {
        var command = new LockUnlockDiscussionCommand(discussionId, true, StaffId, request?.Reason);
        var result = await _mediator.Send(command, ct);
        return Ok(ApiResponse<ModerationActionResponseDto>.Ok(result, result.Message));
    }

    /// <summary>
    /// 2. Unlock a discussion (question comments).
    /// </summary>
    [HttpPut("discussions/{discussionId:long}/unlock")]
    [ProducesResponseType(typeof(ApiResponse<ModerationActionResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UnlockDiscussion(
        long discussionId,
        [FromBody] ModerationActionRequest? request,
        CancellationToken ct)
    {
        var command = new LockUnlockDiscussionCommand(discussionId, false, StaffId, request?.Reason);
        var result = await _mediator.Send(command, ct);
        return Ok(ApiResponse<ModerationActionResponseDto>.Ok(result, result.Message));
    }

    /// <summary>
    /// 3. Hide content (QUESTION, ARTICLE, ANSWER, COMMENT).
    /// </summary>
    [HttpPut("content/{targetType}/{targetId:long}/hide")]
    [ProducesResponseType(typeof(ApiResponse<ModerationActionResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> HideContent(
        string targetType,
        long targetId,
        [FromBody] ModerationActionRequest? request,
        CancellationToken ct)
    {
        var command = new HideUnhideContentCommand(targetType, targetId, true, StaffId, request?.Reason);
        var result = await _mediator.Send(command, ct);
        return Ok(ApiResponse<ModerationActionResponseDto>.Ok(result, result.Message));
    }

    /// <summary>
    /// 4. Unhide content.
    /// </summary>
    [HttpPut("content/{targetType}/{targetId:long}/unhide")]
    [ProducesResponseType(typeof(ApiResponse<ModerationActionResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UnhideContent(
        string targetType,
        long targetId,
        [FromBody] ModerationActionRequest? request,
        CancellationToken ct)
    {
        var command = new HideUnhideContentCommand(targetType, targetId, false, StaffId, request?.Reason);
        var result = await _mediator.Send(command, ct);
        return Ok(ApiResponse<ModerationActionResponseDto>.Ok(result, result.Message));
    }

    /// <summary>
    /// 5. Pin discussion/content to course node.
    /// Supports:
    ///   PUT api/governance/moderation/discussions/{discussionId}/pin
    ///   PUT api/governance/moderation/nodes/{nodeId}/pin/{discussionId}
    /// </summary>
    [HttpPut("discussions/{discussionId:long}/pin")]
    [HttpPut("nodes/{nodeId:long}/pin/{discussionId:long}")]
    [ProducesResponseType(typeof(ApiResponse<ModerationActionResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> PinDiscussion(
        long discussionId,
        [FromRoute] long? nodeId,
        [FromBody] ModerationActionRequest? request,
        CancellationToken ct)
    {
        var command = new PinUnpinDiscussionCommand(discussionId, true, StaffId, request?.Reason, nodeId);
        var result = await _mediator.Send(command, ct);
        return Ok(ApiResponse<ModerationActionResponseDto>.Ok(result, result.Message));
    }

    /// <summary>
    /// 6. Unpin discussion/content from course node.
    /// Supports:
    ///   PUT api/governance/moderation/discussions/{discussionId}/unpin
    ///   PUT api/governance/moderation/nodes/{nodeId}/unpin/{discussionId}
    /// </summary>
    [HttpPut("discussions/{discussionId:long}/unpin")]
    [HttpPut("nodes/{nodeId:long}/unpin/{discussionId:long}")]
    [ProducesResponseType(typeof(ApiResponse<ModerationActionResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UnpinDiscussion(
        long discussionId,
        [FromRoute] long? nodeId,
        [FromBody] ModerationActionRequest? request,
        CancellationToken ct)
    {
        var command = new PinUnpinDiscussionCommand(discussionId, false, StaffId, request?.Reason, nodeId);
        var result = await _mediator.Send(command, ct);
        return Ok(ApiResponse<ModerationActionResponseDto>.Ok(result, result.Message));
    }

    /// <summary>
    /// 7. Issue formal warning to user.
    /// Supports:
    ///   POST api/governance/moderation/users/{userId}/warn
    ///   POST api/governance/moderation/warn-user
    /// </summary>
    [HttpPost("warn-user")]
    [HttpPost("users/{userId:long}/warn")]
    [ProducesResponseType(typeof(ApiResponse<ModerationActionResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> IssueWarning(
        long? userId,
        [FromBody] IssueWarningRequest request,
        CancellationToken ct)
    {
        var targetId = userId ?? request.TargetUserId;
        var reason = !string.IsNullOrWhiteSpace(request.ResolvedReason) ? request.ResolvedReason : request.Reason ?? string.Empty;
        var command = new IssueWarningToUserCommand(targetId, StaffId, reason, request.ExpiresAt);
        var result = await _mediator.Send(command, ct);
        return Ok(ApiResponse<ModerationActionResponseDto>.Ok(result, result.Message));
    }

    /// <summary>
    /// 8. View community content list (moderation queue / filtered by status or course node).
    /// </summary>
    [HttpGet("content")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CommunityContentItemDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetContentList(
        [FromQuery] string? contentType = null,
        [FromQuery] string? status = null,
        [FromQuery] long? courseNodeId = null,
        [FromQuery] string? searchTerm = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = new GetCommunityContentListQuery(contentType, status, courseNodeId, searchTerm, pageNumber, pageSize);
        var result = await _mediator.Send(query, ct);
        return Ok(ApiResponse<PagedResult<CommunityContentItemDto>>.Ok(result, $"Retrieved {result.TotalCount} community content items."));
    }

    /// <summary>
    /// 9. View community content detail with reports and moderation history.
    /// </summary>
    [HttpGet("content/{targetType}/{targetId:long}")]
    [ProducesResponseType(typeof(ApiResponse<CommunityContentDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetContentDetail(
        string targetType,
        long targetId,
        CancellationToken ct = default)
    {
        var query = new GetCommunityContentDetailQuery(targetType, targetId);
        var result = await _mediator.Send(query, ct);
        return Ok(ApiResponse<CommunityContentDetailDto>.Ok(result, "Community content retrieved successfully."));
    }
}
