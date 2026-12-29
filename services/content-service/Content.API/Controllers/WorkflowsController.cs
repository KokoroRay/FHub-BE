using System.Security.Claims;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.Workflows;
using Content.Application.Features.Commands.Workflows;
using Content.Application.Features.Queries.Workflows;
using Content.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

// Controller quản lý quy trình hướng dẫn theo từng bước (Workflow)
[ApiController]
[Route("api/content/workflows")]
[Authorize(Roles = "Student,Alumni,SchoolRepresentative,CommunityModerator,Admin,Staff")] // Cho phép người dùng đã đăng nhập có vai trò hợp lệ truy cập
[Produces("application/json")]
public sealed class WorkflowsController(IMediator mediator) : ControllerBase
{
    // Lấy UserId từ claim "sub" của JWT Token
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new WorkflowException("UNAUTHORIZED", "A valid subject claim is required.");

    // Lấy UserId tùy chọn (trả về 0 nếu là khách vãng lai chưa đăng nhập)
    private long OptionalUserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0 ? id : 0;

    // Tạo mới một quy trình (tối thiểu 1 bước) ở trạng thái nháp (DRAFT)
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<WorkflowDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody] CreateWorkflowRequest request,
        CancellationToken ct = default)
    {
        var command = new CreateWorkflowCommand(UserId, request);
        var result  = await mediator.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.WorkflowId }, OkData(result));
    }

    // Lấy danh sách quy trình có phân trang (mine=true lấy tất cả của bản thân; ngược lại chỉ lấy PUBLISHED; cho phép khách xem)
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<WorkflowPage>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List(
        [FromQuery] long?   courseId    = null,
        [FromQuery] string? search      = null,
        [FromQuery] bool    mine        = false,
        [FromQuery] int     pageNumber  = 1,
        [FromQuery] int     pageSize    = 20,
        [FromQuery] string? sortBy      = null,
        CancellationToken ct = default)
    {
        if (mine && OptionalUserId <= 0)
            return Unauthorized();
        var query = new GetWorkflowsListQuery(OptionalUserId, courseId, search, mine, pageNumber, pageSize, sortBy);
        var page  = await mediator.Send(query, ct);
        return Ok(OkData(page));
    }

    // Xem chi tiết một quy trình kèm toàn bộ các bước theo thứ tự và thẻ gắn kèm (cho phép khách xem)
    [HttpGet("{id:long}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<WorkflowDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id, CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetWorkflowDetailQuery(OptionalUserId, id), ct);
        return Ok(OkData(result));
    }

    // Cập nhật toàn bộ quy trình (thay thế danh sách bước cũ; chỉ tác giả gốc được phép sửa)
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<WorkflowDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateWorkflowRequest request,
        CancellationToken ct = default)
    {
        var command = new UpdateWorkflowCommand(UserId, id, request);
        var result  = await mediator.Send(command, ct);
        return Ok(OkData(result));
    }

    // Xóa mềm một quy trình (chỉ tác giả gốc được phép xóa)
    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct = default)
    {
        await mediator.Send(new DeleteWorkflowCommand(UserId, id), ct);
        return Ok(new ApiResponse<object>(true, "Workflow deleted successfully.", null));
    }

    // Đóng gói dữ liệu trả về theo định dạng ApiResponse thành công
    private static ApiResponse<T> OkData<T>(T data) =>
        new(true, "Request completed successfully.", data);
}
