using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Courses;
using Taxonomy.Application.Features.Commands.Courses;
using Taxonomy.Application.Features.Queries.Courses;

namespace Taxonomy.API.Controllers;

/*
 * LUỒNG DỮ LIỆU COURSES CONTROLLER (TỪ TRÊN XUỐNG DƯỚI):
 * 1. Nhận HTTP request từ Client/Ingress (`/api/courses`, `/api/course-nodes`, `/api/taxonomy/courses`) sau khi qua Middleware/Auth.
 * 2. Trích xuất `UserId` từ JWT (tùy chọn với GET công khai, bắt buộc với Follow/Unfollow) và bind tham số query/route.
 * 3. Đóng gói thành MediatR Query/Command (vd: `FollowCourseCommand`, `UnfollowCourseCommand`, `GetCoursesQuery`) rồi gửi qua `_mediator.Send(...)`.
 * 4. Nhận `ApiResponse<T>` / `PagedResult<CourseDto>` từ Handler và trả HTTP response về lại Client.
 */

// Controller quản lý danh mục môn học (Course Nodes) và tính năng theo dõi môn học
[ApiController]
[Route("api/courses")]
[Route("api/course-nodes")]
[Route("api/taxonomy/courses")]
[Produces("application/json")]
public class CoursesController : ControllerBase
{
    private readonly IMediator _mediator;

    public CoursesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // Lấy danh sách môn học có phân trang, tìm kiếm và bộ lọc theo cơ sở, ngành, học kỳ, thẻ; trả kèm trạng thái theo dõi nếu đã đăng nhập
    [HttpGet]
    [AllowAnonymous] // Cho phép tra cứu công khai danh sách môn học
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CourseDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<CourseDto>>>> GetCourses(
        [FromQuery] string? search,
        [FromQuery] long? campusId,
        [FromQuery] long? majorId,
        [FromQuery] short? semester,
        [FromQuery] long? tagId,
        [FromQuery] string? tag,
        [FromQuery] bool? isActive,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = GetCurrentUserId();
        // Mặc định chỉ lấy môn học đang hoạt động nếu không truyền tham số isActive
        var effectiveIsActive = isActive ?? true;

        var query = new GetCoursesQuery(
            SearchTerm: search,
            IsActive: effectiveIsActive,
            PageNumber: pageNumber,
            PageSize: pageSize,
            CampusId: campusId,
            MajorId: majorId,
            SemesterNumber: semester,
            TagId: tagId,
            TagName: tag,
            CurrentUserId: currentUserId
        );
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<CourseDto>>.Ok(result, $"Lấy thành công {result.Items.Count} môn học."));
    }

    // Xem chi tiết một môn học kèm thẻ, chương trình đào tạo liên kết, số người theo dõi và trạng thái theo dõi
    [HttpGet("{id:long}")]
    [AllowAnonymous] // Cho phép xem công khai chi tiết môn học
    [ProducesResponseType(typeof(ApiResponse<CourseDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CourseDetailDto>>> GetCourseById(
        long id,
        CancellationToken cancellationToken)
    {
        var currentUserId = GetCurrentUserId();
        var query = new GetCourseByIdQuery(id, currentUserId);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<CourseDetailDto>.Ok(result, $"Lấy thông tin môn học {id} thành công."));
    }

    // Sinh viên theo dõi một không gian môn học (yêu cầu userId hợp lệ)
    [HttpPost("{id:long}/follow")]
    [ProducesResponseType(typeof(ApiResponse<CourseFollowResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CourseFollowResponse>>> FollowCourse(
        long id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue || userId.Value <= 0)
        {
            return Unauthorized(ApiResponse.Fail("Yêu cầu xác thực tài khoản sinh viên hợp lệ."));
        }

        var command = new FollowCourseCommand(id, userId.Value);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<CourseFollowResponse>.Ok(result, result.Message));
    }

    // Sinh viên hủy theo dõi một không gian môn học (yêu cầu userId hợp lệ)
    [HttpDelete("{id:long}/follow")]
    [HttpPost("{id:long}/unfollow")]
    [ProducesResponseType(typeof(ApiResponse<CourseFollowResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CourseFollowResponse>>> UnfollowCourse(
        long id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue || userId.Value <= 0)
        {
            return Unauthorized(ApiResponse.Fail("Yêu cầu xác thực tài khoản sinh viên hợp lệ."));
        }

        var command = new UnfollowCourseCommand(id, userId.Value);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<CourseFollowResponse>.Ok(result, result.Message));
    }

    // Tạo mới một môn học
    [HttpPost]
    [Authorize(Roles = "Admin")] // Chỉ Admin mới có quyền tạo môn học
    [ProducesResponseType(typeof(ApiResponse<CourseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<CourseDto>>> CreateCourse(
        [FromBody] CreateCourseRequest request,
        CancellationToken cancellationToken)
    {
        var adminId = GetCurrentUserId();
        var command = new CreateCourseCommand(
            CourseCode: request.CourseCode,
            CourseName: request.CourseName,
            Description: request.Description,
            CreditCount: request.CreditCount,
            AdminStaffId: adminId
        );

        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetCourseById), new { id = result.CourseId }, 
            ApiResponse<CourseDto>.Created(result, "Tạo môn học mới thành công."));
    }

    // Cập nhật thông tin môn học theo Id
    [HttpPut("{id:long}")]
    [Authorize(Roles = "Admin")] // Chỉ Admin mới có quyền cập nhật môn học
    [ProducesResponseType(typeof(ApiResponse<CourseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<CourseDto>>> UpdateCourse(
        long id,
        [FromBody] UpdateCourseRequest request,
        CancellationToken cancellationToken)
    {
        var adminId = GetCurrentUserId();
        var command = new UpdateCourseCommand(
            CourseId: id,
            CourseCode: request.CourseCode,
            CourseName: request.CourseName,
            Description: request.Description,
            CreditCount: request.CreditCount,
            IsActive: request.IsActive,
            AdminStaffId: adminId
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<CourseDto>.Ok(result, "Cập nhật thông tin môn học thành công."));
    }

    // Xóa mềm (ngừng kích hoạt) một môn học
    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Admin")] // Chỉ Admin mới có quyền xóa mềm môn học
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> DeleteCourse(
        long id,
        CancellationToken cancellationToken)
    {
        var adminId = GetCurrentUserId();
        var command = new DeleteCourseCommand(id, adminId);
        
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    // Trích xuất Id người dùng hiện tại từ JWT claims hoặc header X-User-Id (trả null nếu ẩn danh)
    private long? GetCurrentUserId()
    {
        var claimVal = User.FindFirst("sub")?.Value 
            ?? User.FindFirst("staff_id")?.Value 
            ?? User.FindFirst("user_id")?.Value
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (long.TryParse(claimVal, out var parsedId))
        {
            return parsedId;
        }

        if (Request.Headers.TryGetValue("X-User-Id", out var headerVal) &&
            long.TryParse(headerVal.FirstOrDefault(), out var headerUserId))
        {
            return headerUserId;
        }

        return null;
    }
}
