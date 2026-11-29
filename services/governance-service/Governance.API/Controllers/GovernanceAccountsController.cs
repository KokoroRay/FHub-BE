using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.GovernanceAccounts;
using Governance.Application.Features.Commands.GovernanceAccounts;
using Governance.Application.Features.Queries.GovernanceAccounts;

namespace Governance.API.Controllers;

// Controller quản lý tài khoản quản trị (Governance Accounts)
[ApiController]
[Route("api/governance-accounts")]
// Chỉ cho phép Admin thực hiện các thao tác quản lý tài khoản quản trị
[Authorize(Roles = "Admin")]
[Produces("application/json")]
public sealed class GovernanceAccountsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<GovernanceAccountsController> _logger;

    public GovernanceAccountsController(IMediator mediator, ILogger<GovernanceAccountsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    // Lấy danh sách tài khoản quản trị có phân trang và lọc theo vai trò, trạng thái hoạt động
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<GovernanceAccountDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetList(
        [FromQuery] string? governanceRole,
        [FromQuery] bool? isActive,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetGovernanceAccountsListQuery(governanceRole, isActive, pageNumber, pageSize),
            cancellationToken);

        return Ok(ApiResponse<PagedResult<GovernanceAccountDto>>.Ok(result,
            $"Retrieved {result.TotalCount} governance account(s)."));
    }

    // Xem chi tiết một tài khoản quản trị kèm lịch sử hành động và yêu cầu xác minh
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<GovernanceAccountDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetById(
        long id,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetGovernanceAccountByIdQuery(id), cancellationToken);
        return Ok(ApiResponse<GovernanceAccountDetailDto>.Ok(result));
    }

    // Áp dụng biện pháp xử lý (SUSPEND | MUTE | WARN) lên tài khoản mục tiêu; SUSPEND sẽ vô hiệu hóa tài khoản ngay lập tức
    [HttpPost("{id:long}/actions")]
    [ProducesResponseType(typeof(ApiResponse<GovernanceActionDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ApplyAction(
        long id,
        [FromBody] CreateGovernanceActionRequest request,
        CancellationToken cancellationToken = default)
    {
        var performedByAccountId = GetActorAccountId();

        var command = new CreateGovernanceActionCommand(
            TargetAccountId: id,
            PerformedByAccountId: performedByAccountId,
            ActionType: request.ActionType,
            Reason: request.Reason,
            ExpiresAt: request.ExpiresAt);

        var result = await _mediator.Send(command, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id },
            ApiResponse<GovernanceActionDto>.Created(result, $"Governance action '{request.ActionType}' applied successfully."));
    }

    // Cập nhật vai trò quản trị của tài khoản (ví dụ: nâng quyền lên COMMUNITYMODERATOR hoặc ADMIN)
    [HttpPut("{id:long}/role")]
    [ProducesResponseType(typeof(ApiResponse<GovernanceAccountDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateRole(
        long id,
        [FromBody] UpdateGovernanceRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        var performerId = GetActorAccountId();

        var command = new UpdateGovernanceAccountRoleCommand(id, request.GovernanceRole, performerId);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<GovernanceAccountDto>.Ok(result, $"Account role updated to '{result.GovernanceRole}'."));
    }

    // Vô hiệu hóa vĩnh viễn tài khoản và ghi nhận nhật ký WIPE_DATA (xóa mềm; dữ liệu chi tiết do các service liên quan xử lý qua event)
    [HttpDelete("{id:long}/wipe")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> WipeAccount(
        long id,
        [FromBody] WipeUserAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        var performedByAccountId = GetActorAccountId();

        await _mediator.Send(
            new WipeUserAccountCommand(id, performedByAccountId, request.Reason),
            cancellationToken);

        return Ok(ApiResponse.Ok($"Account '{id}' has been wiped and deactivated successfully."));
    }

    // Lấy ID tài khoản người thực hiện từ claim JWT, header X-Governance-Account-Id hoặc mặc định là 1
    private long GetActorAccountId()
    {
        var subClaim = User.FindFirst("sub")?.Value 
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (long.TryParse(subClaim, out var parsedSub) && parsedSub > 0)
        {
            return parsedSub;
        }

        if (HttpContext.Request.Headers.TryGetValue("X-Governance-Account-Id", out var adminIdHeader)
            && long.TryParse(adminIdHeader, out var parsedId) && parsedId > 0)
        {
            return parsedId;
        }

        return 1L;
    }
}
