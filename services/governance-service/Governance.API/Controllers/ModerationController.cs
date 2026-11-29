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

// Controller kiểm duyệt nội dung cộng đồng (khóa/mở khóa, ẩn/hiện, ghim/bỏ ghim, cảnh cáo người dùng)
[ApiController]
[Route("api/governance/moderation")]
// Chỉ cho phép Admin và Community Moderator truy cập các thao tác kiểm duyệt
[Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")]
[Produces("application/json")]
public sealed class ModerationController : ControllerBase
{
    private readonly IMediator _mediator;

    public ModerationController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // Lấy StaffId từ claim "sub" của JWT token, bắt buộc phải hợp lệ
    private long StaffId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new GovernanceException("UNAUTHORIZED: A valid subject claim is required.");

    // Khóa thảo luận (chặn thêm bình luận mới vào câu hỏi)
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

    // Mở khóa thảo luận để cho phép bình luận trở lại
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

    // Ẩn nội dung vi phạm (QUESTION, ARTICLE, ANSWER, COMMENT)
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

    // Khôi phục hiển thị nội dung đã bị ẩn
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

    // Ghim thảo luận hoặc nội dung lên đầu nút khóa học (course node)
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

    // Bỏ ghim thảo luận hoặc nội dung khỏi nút khóa học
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

    // Gửi cảnh cáo chính thức tới người dùng vi phạm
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

    // Lấy danh sách nội dung cộng đồng trong hàng đợi kiểm duyệt (hỗ trợ lọc theo loại, trạng thái, khóa học, từ khóa)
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

    // Xem chi tiết nội dung cộng đồng kèm danh sách báo cáo vi phạm và lịch sử kiểm duyệt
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
