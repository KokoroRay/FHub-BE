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

/// <summary>
/// Support Ticket Management API for Student role.
/// Base route: /api/student/support-tickets
/// </summary>
[ApiController]
[Route("api/student/support-tickets")]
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

    /// <summary>
    /// Student creates a new support ticket.
    /// </summary>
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

    /// <summary>
    /// Student views list of their own support tickets with pagination and filtering.
    /// </summary>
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

    /// <summary>
    /// Student views detailed information and conversation thread of their own support ticket.
    /// </summary>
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

    /// <summary>
    /// Student replies to their own active support ticket.
    /// </summary>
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

    /// <summary>
    /// Student updates status of their own support ticket (e.g. close ticket or reopen within 7 days).
    /// </summary>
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

