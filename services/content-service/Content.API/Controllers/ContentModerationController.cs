using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.Moderation;
using Content.Application.Interfaces;
using Content.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

[ApiController]
[Route("api/content/moderation")]
public sealed class ContentModerationController : ControllerBase
{
    private readonly IContentModerationService _moderationService;

    public ContentModerationController(IContentModerationService moderationService)
    {
        _moderationService = moderationService;
    }

    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new ArticleException("UNAUTHORIZED", "A valid user token is required.");

    private long StaffId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new ArticleException("UNAUTHORIZED", "A valid operator token is required.");

    /// <summary>
    /// Fast 2-stage scan for any text or post content.
    /// </summary>
    [HttpPost("scan")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<ContentScanResult>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ScanContent([FromBody] ContentScanRequest request, CancellationToken ct)
    {
        var effectiveRequest = request with { AuthorUserId = UserId };
        var result = await _moderationService.ScanAndModerateAsync(effectiveRequest, ct);
        return Ok(new ApiResponse<ContentScanResult>(true, "Scan completed successfully.", result));
    }

    /// <summary>
    /// User submits an appeal for their quarantined post within the 3-day window.
    /// </summary>
    [HttpPost("appeal")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SubmitAppeal([FromBody] SubmitAppealRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.AppealReason))
        {
            return BadRequest(new ApiResponse<bool>(false, "Lý do kháng cáo không được để trống.", false));
        }

        var result = await _moderationService.SubmitAppealAsync(UserId, request, ct);
        return Ok(new ApiResponse<bool>(true, "Yêu cầu kháng cáo của bạn đã được gửi tới Ban quản trị.", result));
    }

    /// <summary>
    /// User views their own quarantined / pending review content items.
    /// </summary>
    [HttpGet("my-quarantine")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyQuarantinedItems(CancellationToken ct)
    {
        var items = await _moderationService.GetUserQuarantinedItemsAsync(UserId, ct);
        return Ok(new ApiResponse<object>(true, $"Tìm thấy {items.Count} nội dung trong danh sách tạm giữ.", items));
    }

    /// <summary>
    /// Operator (Admin / Moderator / Staff) views moderation & appeal review queue.
    /// </summary>
    [HttpGet("queue")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Staff,SchoolRepresentative")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetModerationQueue([FromQuery] string? status = null, CancellationToken ct = default)
    {
        var items = await _moderationService.GetModerationQueueAsync(status, ct);
        return Ok(new ApiResponse<object>(true, $"Lấy thành công {items.Count} mục cần kiểm duyệt.", items));
    }

    /// <summary>
    /// Operator decides to APPROVE or REJECT a pending / appealed item.
    /// </summary>
    [HttpPost("decision")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Staff,SchoolRepresentative")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ProcessOperatorDecision([FromBody] OperatorDecisionRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Decision))
        {
            return BadRequest(new ApiResponse<bool>(false, "Quyết định phải là APPROVE hoặc REJECT.", false));
        }

        var result = await _moderationService.ProcessOperatorDecisionAsync(StaffId, request, ct);
        var message = string.Equals(request.Decision, "APPROVE", StringComparison.OrdinalIgnoreCase)
            ? "Đã phê duyệt và khôi phục nội dung thành công."
            : "Đã từ chối nội dung thành công.";

        return Ok(new ApiResponse<bool>(true, message, result));
    }
}
