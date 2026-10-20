using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Verifications;
using Governance.Application.Features.Commands.Verifications;
using Governance.Application.Interfaces;
using System.Security.Claims;

namespace Governance.API.Controllers;

/// <summary>
/// Endpoints quản lý yêu cầu xác minh tài khoản thủ công.
/// - Student: nộp yêu cầu (POST /)
/// - Admin: xem danh sách yêu cầu (GET /)
/// - Admin: xem chi tiết yêu cầu của user (GET /user/{userId})
/// - Admin: duyệt/từ chối yêu cầu (PUT /{id}/process)
/// </summary>
[ApiController]
[Route("api/manual-verifications")]
[Produces("application/json")]
public sealed class ManualVerificationsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IVerificationRequestRepository _requestRepository;
    private readonly IGovernanceAccountRepository _accountRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<ManualVerificationsController> _logger;

    public ManualVerificationsController(
        IMediator mediator,
        IVerificationRequestRepository requestRepository,
        IGovernanceAccountRepository accountRepository,
        IMapper mapper,
        ILogger<ManualVerificationsController> logger)
    {
        _mediator = mediator;
        _requestRepository = requestRepository;
        _accountRepository = accountRepository;
        _mapper = mapper;
        _logger = logger;
    }

    // ══════════════════════════════════════════════════════════════════════════
    // GET /api/manual-verifications
    // Admin: Xem danh sách yêu cầu xác minh tài khoản
    // ══════════════════════════════════════════════════════════════════════════
    [HttpGet]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ManualVerificationRequestDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetList(
        [FromQuery] string? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var items = await _requestRepository.GetListAsync(status, pageNumber, pageSize, cancellationToken);
        var dtos = _mapper.Map<IReadOnlyList<ManualVerificationRequestDto>>(items);
        return Ok(ApiResponse<IReadOnlyList<ManualVerificationRequestDto>>.Ok(dtos, $"Retrieved {dtos.Count} verification request(s)."));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // GET /api/manual-verifications/user/{userId}
    // Xem yêu cầu xác minh gần nhất của user
    // ══════════════════════════════════════════════════════════════════════════
    [HttpGet("user/{userId:long}")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")]
    [ProducesResponseType(typeof(ApiResponse<ManualVerificationRequestDto?>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByUserId(
        long userId,
        CancellationToken cancellationToken = default)
    {
        var request = await _requestRepository.GetLatestByUserIdAsync(userId, cancellationToken)
            ?? await _requestRepository.GetPendingByAccountIdAsync(userId, cancellationToken);
        var dto = request != null ? _mapper.Map<ManualVerificationRequestDto>(request) : null;
        return Ok(ApiResponse<ManualVerificationRequestDto?>.Ok(dto));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // GET /api/manual-verifications/{id}
    // Xem chi tiết yêu cầu xác minh theo ID
    // ══════════════════════════════════════════════════════════════════════════
    [HttpGet("{id:long}")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")]
    [ProducesResponseType(typeof(ApiResponse<ManualVerificationRequestDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        long id,
        CancellationToken cancellationToken = default)
    {
        var request = await _requestRepository.GetByIdAsync(id, cancellationToken);
        if (request == null)
            return NotFound(ApiResponse.Fail($"Manual verification request '{id}' not found."));

        var dto = _mapper.Map<ManualVerificationRequestDto>(request);
        return Ok(ApiResponse<ManualVerificationRequestDto>.Ok(dto));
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
        var subClaim = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!long.TryParse(subClaim, out var requesterUserId) || requesterUserId <= 0)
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
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")]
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

        // Ensure reviewer GovernanceAccount exists in Governance DB
        var reviewer = await _accountRepository.GetByStaffIdAsync(reviewerAccountId, cancellationToken)
            ?? await _accountRepository.GetByIdAsync(reviewerAccountId, cancellationToken);
        if (reviewer == null)
        {
            reviewer = new Governance.Domain.Entities.GovernanceAccount
            {
                StaffId = reviewerAccountId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            await _accountRepository.AddAsync(reviewer, cancellationToken);
            await _accountRepository.SaveChangesAsync(cancellationToken);
        }

        var command = new ProcessVerificationRequestCommand(
            ManualVerificationRequestId: id,
            ReviewerAccountId: reviewer.GovernanceAccountId,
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
