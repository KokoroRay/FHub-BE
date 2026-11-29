using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Identity.Application.DTOs.Common;
using Identity.Application.DTOs.Staff;
using Identity.Application.Features.Commands.Staff.CreateStaff;
using Identity.Application.Features.Commands.Staff.DeleteStaff;
using Identity.Application.Features.Commands.Staff.UpdateStaff;
using Identity.Application.Features.Commands.Staff.UpdateStaffStatus;
using Identity.Application.Features.Queries.Staff.GetStaffById;
using Identity.Application.Features.Queries.Staff.GetStaffList;

namespace Identity.API.Controllers;

// Controller quản lý tài khoản nhân sự vận hành (SchoolRepresentative, CommunityModerator, Admin)
[ApiController]
[Route("api/staff")]
[Route("api/identity/staff")]
// Chỉ Admin mới có quyền truy cập các endpoint quản lý tài khoản nhân sự
[Authorize(Roles = "Admin")]
[Produces("application/json")]
public class StaffController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<StaffController> _logger;

    public StaffController(IMediator mediator, ILogger<StaffController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    // Lấy danh sách nhân sự có phân trang, tìm kiếm và lọc theo vai trò, cơ sở, trạng thái
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<StaffSummaryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<PagedResult<StaffSummaryDto>>>> GetStaffList(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] string? campus,
        [FromQuery] string? status,
        [FromQuery] bool? isActive,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetStaffListQuery(search, role, campus, status, isActive, pageNumber, pageSize);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<StaffSummaryDto>>.Ok(result, $"Retrieved {result.Items.Count} staff member(s)."));
    }

    // Xem chi tiết tài khoản nhân sự theo ID (kèm vai trò, phòng ban, thông tin bảo mật và lịch sử trạng thái)
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<StaffDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<StaffDetailDto>>> GetStaffById(
        long id,
        CancellationToken cancellationToken = default)
    {
        var query = new GetStaffByIdQuery(id);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<StaffDetailDto>.Ok(result, $"Retrieved staff member {id}."));
    }

    // Tạo mới tài khoản nhân sự (SchoolRepresentative, CommunityModerator, Admin, Staff)
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<StaffResultDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<StaffResultDto>>> CreateStaff(
        [FromBody] CreateStaffRequest request,
        CancellationToken cancellationToken)
    {
        long? adminId = GetCurrentAdminId();

        var command = new CreateStaffCommand(
            Email: request.Email,
            FullName: request.FullName,
            StaffCode: request.StaffCode,
            Role: request.Role ?? request.RoleCode,
            Department: request.Department,
            Campus: request.Campus,
            Password: request.Password,
            AdminActorId: adminId
        );

        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetStaffById), new { id = result.StaffId }, ApiResponse<StaffResultDto>.Created(result, "Staff account created successfully."));
    }

    // Cập nhật thông tin hồ sơ nhân sự (họ tên, phòng ban, cơ sở, vai trò)
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<StaffDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<StaffDetailDto>>> UpdateStaff(
        long id,
        [FromBody] UpdateStaffRequest request,
        CancellationToken cancellationToken)
    {
        long? adminId = GetCurrentAdminId();

        var command = new UpdateStaffCommand(
            StaffId: id,
            FullName: request.FullName,
            Department: request.Department,
            Campus: request.Campus,
            Role: request.Role ?? request.RoleCode,
            AdminActorId: adminId
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<StaffDetailDto>.Ok(result, $"Staff account {id} updated successfully."));
    }

    // Cập nhật trạng thái tài khoản nhân sự (ACTIVE, SUSPENDED, LOCKED) và thu hồi các phiên đang hoạt động khi khóa/tạm ngưng
    [HttpPatch("{id:long}/status")]
    [ProducesResponseType(typeof(ApiResponse<StaffDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<StaffDetailDto>>> UpdateStatus(
        long id,
        [FromBody] UpdateStaffStatusRequest request,
        CancellationToken cancellationToken)
    {
        long? adminId = GetCurrentAdminId();

        var command = new UpdateStaffStatusCommand(
            TargetStaffId: id,
            NewStatus: request.NewStatus,
            Reason: request.Reason,
            AdminActorId: adminId
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<StaffDetailDto>.Ok(result, $"Staff account status updated to {result.AccountStatus}."));
    }

    // Xóa mềm tài khoản nhân sự (chuyển trạng thái DELETED, tăng TokenVersion và thu hồi toàn bộ phiên)
    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse>> DeleteStaff(
        long id,
        [FromBody] DeleteStaffRequest request,
        CancellationToken cancellationToken)
    {
        long? adminId = GetCurrentAdminId();

        var command = new DeleteStaffCommand(
            TargetStaffId: id,
            Reason: request.Reason,
            AdminActorId: adminId
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    // Lấy ID của Admin đang thực hiện thao tác từ claim "sub" trong JWT
    private long? GetCurrentAdminId()
    {
        var subClaim = User.FindFirst("sub")?.Value 
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return long.TryParse(subClaim, out var parsedId) ? parsedId : null;
    }
}
