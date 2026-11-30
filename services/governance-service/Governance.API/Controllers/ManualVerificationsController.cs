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

// Controller quản lý yêu cầu xác minh tài khoản thủ công (Student nộp yêu cầu, Admin/Moderator xem và xét duyệt)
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

    // Lấy danh sách yêu cầu xác minh tài khoản có lọc theo trạng thái và phân trang
    [HttpGet]
    // Chỉ cho phép Admin và Moderator xem danh sách yêu cầu xác minh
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

    // Lấy yêu cầu xác minh gần nhất hoặc đang chờ duyệt của một người dùng theo userId
    // Cho phép chính chủ (Student/Alumni) tự xem trạng thái hồ sơ của mình, hoặc Admin/Moderator xem của bất kỳ ai
    [HttpGet("user/{userId:long}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<ManualVerificationRequestDto?>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetByUserId(
        long userId,
        CancellationToken cancellationToken = default)
    {
        var isPrivileged = User.IsInRole("Admin")
            || User.IsInRole("CommunityModerator")
            || User.IsInRole("Moderator")
            || User.IsInRole("Community Moderator");

        if (!isPrivileged)
        {
            var subClaim = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!long.TryParse(subClaim, out var callerUserId) || callerUserId != userId)
            {
                return Forbid();
            }
        }

        var request = await _requestRepository.GetLatestByUserIdAsync(userId, cancellationToken)
            ?? await _requestRepository.GetPendingByAccountIdAsync(userId, cancellationToken);
        var dto = request != null ? _mapper.Map<ManualVerificationRequestDto>(request) : null;
        return Ok(ApiResponse<ManualVerificationRequestDto?>.Ok(dto));
    }

    // Xem chi tiết một yêu cầu xác minh theo ID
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

    // Sinh viên nộp yêu cầu xác minh tài khoản thủ công
    [HttpPost]
    // Yêu cầu người dùng đã đăng nhập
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
        // Lấy ID người gửi yêu cầu từ JWT token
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

    // Admin hoặc Moderator duyệt hoặc từ chối yêu cầu xác minh đang ở trạng thái PENDING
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
        // Xác định ID người duyệt từ JWT claim hoặc fallback sang header X-Governance-Account-Id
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

        // Đảm bảo tài khoản quản trị của người duyệt đã tồn tại trong Governance DB, nếu chưa có thì tự động tạo mới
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

// Payload yêu cầu xác minh tài khoản thủ công do sinh viên gửi lên
public sealed record SubmitVerificationRequest(
    string VerificationType,
    string? StudentCode,
    string? EvidenceUrl,
    string? RequestReason
);
