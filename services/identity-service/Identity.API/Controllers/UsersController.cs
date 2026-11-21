using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Identity.Application.DTOs.Common;
using Identity.Application.DTOs.Users;
using Identity.Application.Features.Commands.AssignUserRole;
using Identity.Application.Features.Commands.CreateUser;
using Identity.Application.Features.Commands.RevokeUserRole;
using Identity.Application.Features.Queries.GetUserById;
using Identity.Application.Features.Queries.GetUserRoles;
using Identity.Application.Features.Queries.GetUsersList;
using Identity.Application.Features.Commands.UpdateUserAccountStatus;
using Identity.Application.Features.Commands.DeleteUserAccount;

namespace Identity.API.Controllers;

/// <summary>
/// Admin User & Role Management endpoints (Identity Service).
/// Allows Administrators to inspect, assign, and revoke roles (e.g. promote to CommunityModerator).
/// </summary>
[ApiController]
[Route("api/users")]
[Route("api/identity/users")]
[Authorize]
[Produces("application/json")]
public class UsersController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<UsersController> _logger;

    public UsersController(IMediator mediator, ILogger<UsersController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// 0A. List all registered users with pagination, search, and role filtering.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<UserSummaryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<PagedResult<UserSummaryDto>>>> GetUsers(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] string? campus,
        [FromQuery] string? status,
        [FromQuery] bool? isActive,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetUsersListQuery(search, role, campus, status, isActive, pageNumber, pageSize);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<UserSummaryDto>>.Ok(result, $"Retrieved {result.Items.Count} user(s)."));
    }

    /// <summary>
    /// 0B. Get user details by ID.
    /// </summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<UserSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<UserSummaryDto>>> GetUserById(
        long id,
        CancellationToken cancellationToken = default)
    {
        var query = new GetUserByIdQuery(id);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<UserSummaryDto>.Ok(result, $"Retrieved user {id}."));
    }

    /// <summary>
    /// 0C. Create a new user (Admin).
    /// </summary>
    /// <param name="request">User creation payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<CreateUserResultDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<CreateUserResultDto>>> CreateUser(
        [FromBody] CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateUserCommand(
            Email: request.Email,
            FullName: request.FullName,
            StudentId: request.StudentId ?? request.StudentCode,
            Role: request.Role,
            Campus: request.Campus,
            Major: request.Major,
            Password: request.Password
        );
        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetRoles), new { id = result.UserId }, ApiResponse<CreateUserResultDto>.Created(result, "User created successfully."));
    }

    /// <summary>
    /// 1. Assign a Role to a User (e.g. promote to CommunityModerator or Admin).
    /// </summary>
    /// <param name="id">User ID to receive the role.</param>
    /// <param name="request">Role assignment payload containing RoleCode.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("{id:long}/roles")]
    [HttpPost("{id:long}/roles/assign")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<UserRolesResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<UserRolesResultDto>>> AssignRole(
        long id,
        [FromBody] AssignUserRoleRequest request,
        CancellationToken cancellationToken)
    {
        var command = new AssignUserRoleCommand(id, request.RoleCode);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<UserRolesResultDto>.Ok(result, $"Role '{request.RoleCode}' successfully assigned to user {id}."));
    }

    /// <summary>
    /// 2A. Revoke a Role from a User (via DELETE method).
    /// </summary>
    /// <param name="id">User ID whose role is being revoked.</param>
    /// <param name="roleCode">Role code to revoke (e.g. CommunityModerator).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpDelete("{id:long}/roles/{roleCode}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<UserRolesResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<UserRolesResultDto>>> RevokeRole(
        long id,
        string roleCode,
        CancellationToken cancellationToken)
    {
        var command = new RevokeUserRoleCommand(id, roleCode);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<UserRolesResultDto>.Ok(result, $"Role '{roleCode}' successfully revoked from user {id}."));
    }

    /// <summary>
    /// 2B. Revoke a Role from a User (via POST alias for compatibility with HTTP clients unable to send DELETE bodies).
    /// </summary>
    /// <param name="id">User ID whose role is being revoked.</param>
    /// <param name="request">Role revocation payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("{id:long}/roles/revoke")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<UserRolesResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<UserRolesResultDto>>> RevokeRolePost(
        long id,
        [FromBody] RevokeUserRoleRequest request,
        CancellationToken cancellationToken)
    {
        var command = new RevokeUserRoleCommand(id, request.RoleCode);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<UserRolesResultDto>.Ok(result, $"Role '{request.RoleCode}' successfully revoked from user {id}."));
    }

    /// <summary>
    /// 3. Get all active and effective roles assigned to a User.
    /// </summary>
    /// <param name="id">User ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:long}/roles")]
    [ProducesResponseType(typeof(ApiResponse<UserRolesResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")]
    public async Task<ActionResult<ApiResponse<UserRolesResultDto>>> GetRoles(
        long id,
        CancellationToken cancellationToken)
    {
        var query = new GetUserRolesQuery(id);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<UserRolesResultDto>.Ok(result, $"Retrieved roles for user {id}."));
    }

    /// <summary>
    /// 4. Cập nhật trạng thái tài khoản người dùng (VD: Khóa hoặc vô hiệu hóa).
    /// Khi đổi thành SUSPENDED/DELETED, hệ thống tự động thu hồi mọi phiên đăng nhập (sessions) đang active.
    /// </summary>
    [HttpPatch("{id:long}/status")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<UserDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<UserDetailDto>>> UpdateStatus(
        long id,
        [FromBody] UpdateAccountStatusRequest request,
        CancellationToken cancellationToken)
    {
        // Lấy AdminActorId (ID của Admin thực hiện) từ token (claim "sub")
        long? adminId = null;
        var subClaim = User.FindFirst("sub")?.Value 
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (long.TryParse(subClaim, out var parsedAdminId))
        {
            adminId = parsedAdminId;
        }

        var command = new UpdateUserAccountStatusCommand(
            TargetUserId: id,
            NewStatus: request.NewStatus,
            Reason: request.Reason,
            AdminActorId: adminId
        );
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<UserDetailDto>.Ok(result, $"User account status successfully updated to {result.AccountStatus}."));
    }

    /// <summary>
    /// 5. Xóa mềm (Soft Delete) tài khoản người dùng.
    /// Đổi trạng thái thành DELETED, lưu ngày xóa, và thu hồi toàn bộ session đang active.
    /// </summary>
    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse>> DeleteUser(
        long id,
        [FromBody] DeleteUserAccountRequest request,
        CancellationToken cancellationToken)
    {
        long? adminId = null;
        var subClaim = User.FindFirst("sub")?.Value 
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (long.TryParse(subClaim, out var parsedAdminId))
        {
            adminId = parsedAdminId;
        }

        var command = new DeleteUserAccountCommand(
            TargetUserId: id,
            Reason: request.Reason,
            AdminActorId: adminId
        );
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }
}
