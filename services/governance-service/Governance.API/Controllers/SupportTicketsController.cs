using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.SupportTickets;
using Governance.Application.Features.Commands.SupportTickets;
using Governance.Application.Features.Queries.SupportTickets;

namespace Governance.API.Controllers;

// Controller quản lý phiếu hỗ trợ (Support Ticket) dành cho Admin và Moderator
[ApiController]
[Route("api/support-tickets")]
// Chỉ cho phép Admin và Moderator truy cập các endpoint xử lý phiếu hỗ trợ
[Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")]
[Produces("application/json")]
public sealed class SupportTicketsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<SupportTicketsController> _logger;

    public SupportTicketsController(IMediator mediator, ILogger<SupportTicketsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    // Lấy danh sách phiếu hỗ trợ có phân trang và lọc theo trạng thái, độ ưu tiên, danh mục, người gửi/xử lý
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<SupportTicketDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetList(
        [FromQuery] string? status,
        [FromQuery] string? priority,
        [FromQuery] string? category,
        [FromQuery] string? searchTerm,
        [FromQuery] long? submitterAccountId,
        [FromQuery] long? handlerAccountId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetSupportTicketsListQuery
            {
                Status = status,
                Priority = priority,
                Category = category,
                SearchTerm = searchTerm,
                SubmitterAccountId = submitterAccountId,
                HandlerAccountId = handlerAccountId,
                PageNumber = pageNumber,
                PageSize = pageSize
            },
            cancellationToken);

        var pagedResult = new PagedResult<SupportTicketDto>
        {
            Items = result.Items,
            TotalCount = result.TotalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        return Ok(ApiResponse<PagedResult<SupportTicketDto>>.Ok(pagedResult,
            $"Retrieved {result.TotalCount} support ticket(s)."));
    }

    // Xem chi tiết một phiếu hỗ trợ kèm danh sách tin nhắn trao đổi
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<SupportTicketDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetById(
        long id,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetSupportTicketDetailQuery { SupportTicketId = id }, cancellationToken);
        return Ok(ApiResponse<SupportTicketDetailDto>.Ok(result));
    }

    // Gửi phản hồi hoặc ghi chú nội bộ vào phiếu hỗ trợ
    [HttpPost("{id:long}/replies")]
    [ProducesResponseType(typeof(ApiResponse<SupportTicketMessageDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AddReply(
        long id,
        [FromBody] AddSupportTicketReplyRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetActorAccountId(out var senderAccountId))
        {
            return BadRequest(new { type = "BadRequest", title = "Unable to determine governance account identity. Provide a valid JWT token with sub claim or X-Governance-Account-Id header.", status = 400 });
        }

        var command = new AddSupportTicketReplyCommand
        {
            SupportTicketId = id,
            SenderAccountId = senderAccountId,
            Body = request.Body,
            AttachmentUrl = request.AttachmentUrl,
            IsInternalNote = request.IsInternalNote
        };

        var result = await _mediator.Send(command, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id },
            ApiResponse<SupportTicketMessageDto>.Created(result, "Reply added successfully."));
    }

    // Cập nhật trạng thái xử lý của phiếu hỗ trợ
    [HttpPatch("{id:long}/status")]
    [ProducesResponseType(typeof(ApiResponse<SupportTicketDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateStatus(
        long id,
        [FromBody] UpdateSupportTicketStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetActorAccountId(out var handlerAccountId))
        {
            return BadRequest(new { type = "BadRequest", title = "Unable to determine governance account identity. Provide a valid JWT token with sub claim or X-Governance-Account-Id header.", status = 400 });
        }

        var command = new UpdateSupportTicketStatusCommand
        {
            SupportTicketId = id,
            Status = request.Status,
            HandlerAccountId = handlerAccountId
        };

        var result = await _mediator.Send(command, cancellationToken);

        return Ok(ApiResponse<SupportTicketDto>.Ok(result, "Support ticket status updated successfully."));
    }

    // Nhận xử lý phiếu hỗ trợ (gán phiếu cho nhân sự hiện tại)
    [HttpPatch("{id:long}/assign")]
    [ProducesResponseType(typeof(ApiResponse<SupportTicketDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AssignToMe(
        long id,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetActorAccountId(out var handlerAccountId))
        {
            return BadRequest(new { type = "BadRequest", title = "Unable to determine governance account identity. Provide a valid JWT token with sub claim or X-Governance-Account-Id header.", status = 400 });
        }

        var command = new AssignSupportTicketCommand
        {
            SupportTicketId = id,
            HandlerAccountId = handlerAccountId
        };

        var result = await _mediator.Send(command, cancellationToken);

        return Ok(ApiResponse<SupportTicketDto>.Ok(result, "Support ticket assigned successfully."));
    }

    // Lấy ID tài khoản người xử lý từ claim JWT hoặc header X-Governance-Account-Id
    private bool TryGetActorAccountId(out long accountId)
    {
        accountId = 0;
        var subClaim = User.FindFirst("sub")?.Value 
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (long.TryParse(subClaim, out var parsedSub) && parsedSub > 0)
        {
            accountId = parsedSub;
            return true;
        }

        if (HttpContext.Request.Headers.TryGetValue("X-Governance-Account-Id", out var adminIdHeader)
            && long.TryParse(adminIdHeader, out var parsedHeader) && parsedHeader > 0)
        {
            accountId = parsedHeader;
            return true;
        }

        return false;
    }
}

// Payload gửi phản hồi hoặc ghi chú nội bộ cho phiếu hỗ trợ
public class AddSupportTicketReplyRequest
{
    public string Body { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
    public bool IsInternalNote { get; set; }
}

// Payload cập nhật trạng thái phiếu hỗ trợ
public class UpdateSupportTicketStatusRequest
{
    public string Status { get; set; } = string.Empty;
}
