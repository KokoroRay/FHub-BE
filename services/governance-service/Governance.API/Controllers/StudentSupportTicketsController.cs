using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.SupportTickets;
using Governance.Application.Features.Commands.SupportTickets;
using Governance.Application.Features.Queries.SupportTickets;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Governance.API.Controllers;

// Controller quản lý phiếu hỗ trợ (Support Ticket) dành cho sinh viên
[ApiController]
[Route("api/student/support-tickets")]
// Yêu cầu người dùng đã đăng nhập
[Authorize]
[Produces("application/json")]
public sealed class StudentSupportTicketsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<StudentSupportTicketsController> _logger;

    public StudentSupportTicketsController(IMediator mediator, ILogger<StudentSupportTicketsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    // Sinh viên tạo mới một phiếu hỗ trợ
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<SupportTicketDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create(
        [FromBody] CreateSupportTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetStudentUserId(out var studentUserId))
        {
            return BadRequest(new { type = "BadRequest", title = "Unable to determine student identity. Provide a valid JWT token with sub claim or X-Student-User-Id header.", status = 400 });
        }

        var command = new CreateSupportTicketCommand
        {
            SubmitterUserId = studentUserId,
            Subject = request.Subject,
            Category = request.Category,
            Description = request.Description,
            Priority = request.Priority
        };

        var result = await _mediator.Send(command, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.SupportTicketId },
            ApiResponse<SupportTicketDto>.Created(result, "Support ticket created successfully."));
    }

    // Sinh viên xem danh sách phiếu hỗ trợ của chính mình có phân trang và lọc
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<SupportTicketDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetList(
        [FromQuery] string? status,
        [FromQuery] string? priority,
        [FromQuery] string? category,
        [FromQuery] string? searchTerm,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetStudentUserId(out var studentUserId))
        {
            return BadRequest(new { type = "BadRequest", title = "Unable to determine student identity. Provide a valid JWT token with sub claim or X-Student-User-Id header.", status = 400 });
        }

        var query = new GetOwnSupportTicketsListQuery
        {
            SubmitterUserId = studentUserId,
            Status = status,
            Priority = priority,
            Category = category,
            SearchTerm = searchTerm,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        var result = await _mediator.Send(query, cancellationToken);

        return Ok(ApiResponse<PagedResult<SupportTicketDto>>.Ok(result, $"Retrieved {result.TotalCount} support ticket(s)."));
    }

    // Sinh viên xem chi tiết và lịch sử trao đổi của phiếu hỗ trợ do mình tạo
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<SupportTicketDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetById(
        long id,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetStudentUserId(out var studentUserId))
        {
            return BadRequest(new { type = "BadRequest", title = "Unable to determine student identity. Provide a valid JWT token with sub claim or X-Student-User-Id header.", status = 400 });
        }

        var query = new GetOwnSupportTicketDetailQuery
        {
            SupportTicketId = id,
            SubmitterUserId = studentUserId
        };

        var result = await _mediator.Send(query, cancellationToken);

        return Ok(ApiResponse<SupportTicketDetailDto>.Ok(result));
    }

    // Sinh viên gửi phản hồi vào phiếu hỗ trợ đang mở của mình
    [HttpPost("{id:long}/replies")]
    [ProducesResponseType(typeof(ApiResponse<SupportTicketMessageDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> AddReply(
        long id,
        [FromBody] AddOwnSupportTicketReplyRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetStudentUserId(out var studentUserId))
        {
            return BadRequest(new { type = "BadRequest", title = "Unable to determine student identity. Provide a valid JWT token with sub claim or X-Student-User-Id header.", status = 400 });
        }

        var command = new AddOwnSupportTicketReplyCommand
        {
            SupportTicketId = id,
            SubmitterUserId = studentUserId,
            Body = request.Body,
            AttachmentUrl = request.AttachmentUrl
        };

        var result = await _mediator.Send(command, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id },
            ApiResponse<SupportTicketMessageDto>.Created(result, "Reply added successfully."));
    }

    // Sinh viên cập nhật trạng thái phiếu hỗ trợ của mình (ví dụ: đóng hoặc mở lại trong vòng 7 ngày)
    [HttpPatch("{id:long}/status")]
    [ProducesResponseType(typeof(ApiResponse<SupportTicketDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateStatus(
        long id,
        [FromBody] UpdateOwnSupportTicketStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetStudentUserId(out var studentUserId))
        {
            return BadRequest(new { type = "BadRequest", title = "Unable to determine student identity. Provide a valid JWT token with sub claim or X-Student-User-Id header.", status = 400 });
        }

        var command = new UpdateOwnSupportTicketStatusCommand
        {
            SupportTicketId = id,
            SubmitterUserId = studentUserId,
            Status = request.Status
        };

        var result = await _mediator.Send(command, cancellationToken);

        return Ok(ApiResponse<SupportTicketDto>.Ok(result, "Support ticket status updated successfully."));
    }

    // Lấy UserId của sinh viên từ claim JWT hoặc header X-Student-User-Id
    private bool TryGetStudentUserId(out long userId)
    {
        userId = 0;
        var subClaim = User.FindFirst("sub")?.Value 
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (long.TryParse(subClaim, out var parsedSub) && parsedSub > 0)
        {
            userId = parsedSub;
            return true;
        }

        if (HttpContext.Request.Headers.TryGetValue("X-Student-User-Id", out var studentIdHeader)
            && long.TryParse(studentIdHeader, out var parsedHeader) && parsedHeader > 0)
        {
            userId = parsedHeader;
            return true;
        }

        return false;
    }
}

