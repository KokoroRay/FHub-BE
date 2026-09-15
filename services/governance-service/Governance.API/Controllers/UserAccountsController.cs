using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Governance.Application.DTOs;
using Governance.Application.DTOs.UserManagement;
using Governance.Application.Features.UserManagement.Commands;
using Governance.Application.Features.UserManagement.Queries;

namespace Governance.API.Controllers;

[ApiController]
[Route("api/staff/users")]
public class UserAccountsController : ControllerBase
{
    private readonly IMediator _mediator;

    public UserAccountsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// 1. View User Accounts List (Tra cứu danh bạ tài khoản người dùng)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<UserAccountListDto>>> GetUsers(
        [FromQuery] UserFilterQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetUserAccountsListQuery(query), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// 2. View User Account Detail (Xem chi tiết lý lịch số của một tài khoản)
    /// </summary>
    [HttpGet("{userId}")]
    public async Task<ActionResult<UserAccountDetailDto>> GetUserDetail(
        [FromRoute] int userId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetUserAccountDetailQuery(userId), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// 3. Update Account Status - Apply Sanction (Khóa mõm Mute / Đình chỉ Suspend)
    /// </summary>
    [HttpPost("{userId}/sanctions")]
    public async Task<ActionResult<UserSanctionDto>> ApplySanction(
        [FromRoute] int userId,
        [FromBody] ApplySanctionRequest request,
        [FromHeader(Name = "X-Staff-Id")] int? headerStaffId,
        CancellationToken cancellationToken)
    {
        int staffId = headerStaffId ?? 2; // Default to Staff ID 2 if not provided in header
        var result = await _mediator.Send(new ApplyUserSanctionCommand(userId, staffId, request), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// 3.1. Revoke Sanction (Gỡ phạt sớm Mute / Suspend)
    /// </summary>
    [HttpDelete("{userId}/sanctions/active")]
    public async Task<ActionResult> RevokeSanction(
        [FromRoute] int userId,
        [FromBody] RevokeSanctionRequest request,
        [FromHeader(Name = "X-Staff-Id")] int? headerStaffId,
        CancellationToken cancellationToken)
    {
        int staffId = headerStaffId ?? 2;
        await _mediator.Send(new RevokeUserSanctionCommand(userId, staffId, request), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// 5. Delete User Account - Wipe Data (GDPR Right to be Forgotten - Admin Only)
    /// </summary>
    [HttpPost("{userId}/wipe-data")]
    public async Task<ActionResult<WipeUserDataResultDto>> WipeUserData(
        [FromRoute] int userId,
        [FromBody] WipeUserDataRequest request,
        [FromHeader(Name = "X-Admin-Id")] int? headerAdminId,
        CancellationToken cancellationToken)
    {
        int adminId = headerAdminId ?? 1; // Default to Admin ID 1 if not provided in header
        var result = await _mediator.Send(new WipeUserDataCommand(userId, adminId, request), cancellationToken);
        return Ok(result);
    }
}
