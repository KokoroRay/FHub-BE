using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Identity.Application.DTOs.Common;
using Identity.Application.DTOs.Users;
using Identity.Application.Features.Commands.Users.AssignUserRole;
using Identity.Application.Features.Commands.Users.CreateUser;
using Identity.Application.Features.Commands.Users.RevokeUserRole;
using Identity.Application.Features.Queries.Users.GetUserById;
using Identity.Application.Features.Queries.Users.GetUserRoles;
using Identity.Application.Features.Queries.Users.GetUsersList;
using Identity.Application.Features.Commands.Users.UpdateUserAccountStatus;
using Identity.Application.Features.Commands.Users.DeleteUserAccount;

namespace Identity.API.Controllers;

// Controller quản lý tài khoản người dùng và phân quyền vai trò (Identity Service)
[ApiController]
[Route("api/users")]
[Route("api/identity/users")]
// Yêu cầu người dùng đã đăng nhập cho toàn bộ endpoint trong controller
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

    // Lấy danh sách người dùng có phân trang, tìm kiếm và lọc theo vai trò, cơ sở, trạng thái
    [HttpGet]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")]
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

    private long? GetCurrentUserId()
    {
        var subClaim = User?.FindFirst("sub")?.Value
            ?? User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return long.TryParse(subClaim, out var parsedId) && parsedId > 0 ? parsedId : null;
    }

    // Xem thông tin chi tiết một người dùng theo ID
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<UserSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<UserSummaryDto>>> GetUserById(
        long id,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = GetCurrentUserId();
        var isPrivileged = User.IsInRole("Admin") || User.IsInRole("CommunityModerator") || User.IsInRole("Moderator") || User.IsInRole("Community Moderator");
        if (!isPrivileged && currentUserId != id)
        {
            return Forbid();
        }

        var query = new GetUserByIdQuery(id);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<UserSummaryDto>.Ok(result, $"Retrieved user {id}."));
    }

    // Tạo mới tài khoản người dùng (chỉ dành cho Admin)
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

    // Gán thêm vai trò cho người dùng (Admin được gán mọi vai trò; Moderator được cấp Alumni hoặc xác nhận Student khi duyệt KYC)
    [HttpPost("{id:long}/roles")]
    [HttpPost("{id:long}/roles/assign")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")]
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
        var requestedRole = request.RoleCode?.Trim();
        var isModAllowedRole = string.Equals(requestedRole, "Alumni", StringComparison.OrdinalIgnoreCase)
            || string.Equals(requestedRole, "Student", StringComparison.OrdinalIgnoreCase);

        if (!User.IsInRole("Admin") && !isModAllowedRole)
        {
            return Forbid();
        }

        var command = new AssignUserRoleCommand(id, request.RoleCode ?? string.Empty, request.StudentCode);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<UserRolesResultDto>.Ok(result, $"Role '{request.RoleCode}' successfully assigned to user {id}."));
    }

    // Thu hồi một vai trò khỏi người dùng qua phương thức DELETE (chỉ Admin)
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

    // Thu hồi vai trò qua POST (endpoint thay thế cho client không gửi được body với DELETE)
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

    // Lấy danh sách vai trò hiển thị công khai (badge Student / Alumni / Moderator / Admin) cho bất kỳ người dùng nào — không lộ PII
    [HttpGet("{id:long}/public-badge")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<object>>> GetPublicBadge(
        long id,
        CancellationToken cancellationToken)
    {
        var query = new GetUserRolesQuery(id);
        var result = await _mediator.Send(query, cancellationToken);
        var roles = result.EffectiveRoles.Count > 0 ? result.EffectiveRoles : result.DirectRoles;
        return Ok(ApiResponse<object>.Ok(new
        {
            userId = result.UserId,
            roles,
            academicStatus = result.AcademicStatus,
            isExternal = result.IsExternal,
            studentCode = result.StudentCode,
        }, $"Retrieved public badge roles for user {id}."));
    }

    // Lấy toàn bộ danh sách vai trò đang có hiệu lực của một người dùng (Admin hoặc Moderator)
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

    // Cập nhật trạng thái tài khoản người dùng; tự động thu hồi mọi phiên đang active khi đổi sang SUSPENDED/DELETED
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
        // Lấy ID của Admin thực hiện thao tác từ claim "sub" trong token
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

    // Xóa mềm tài khoản người dùng (đổi trạng thái DELETED, lưu thời điểm xóa và thu hồi toàn bộ phiên active)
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
        // Lấy ID của Admin thực hiện thao tác từ claim "sub" trong token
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
