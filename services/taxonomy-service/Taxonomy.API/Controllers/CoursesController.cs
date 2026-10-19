using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Courses;
using Taxonomy.Application.Features.Commands.Courses;
using Taxonomy.Application.Features.Queries.Courses;

namespace Taxonomy.API.Controllers;

/// <summary>
/// Admin Course Management endpoints (Taxonomy Service).
/// Quản lý danh mục môn học của hệ thống.
/// </summary>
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

    /// <summary>
    /// UC18.1 / WBS 16.2: Khám phá danh sách không gian môn học (Course Nodes) có phân trang và bộ lọc phong phú.
    /// Hỗ trợ tìm kiếm theo Mã môn (CourseCode), Tên môn, Campus, Major, Semester, Tags.
    /// Trả về trạng thái is_following nếu sinh viên đã đăng nhập.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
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
        // Mặc định sinh viên chỉ xem môn học đang hoạt động nếu không truyền isActive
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

    /// <summary>
    /// UC18.2 / WBS 16.3: Xem chi tiết không gian môn học (Course Node Detail).
    /// Hiển thị metadata môn học, tags, chương trình đào tạo & ngành học liên kết, số lượng followers và trạng thái theo dõi.
    /// </summary>
    [HttpGet("{id:long}")]
    [AllowAnonymous]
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

    /// <summary>
    /// UC18.3 / WBS 16.6: Sinh viên theo dõi không gian môn học (Follow Course Node).
    /// </summary>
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

    /// <summary>
    /// UC18.3 / WBS 16.6: Sinh viên hủy theo dõi không gian môn học (Unfollow Course Node).
    /// </summary>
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

    /// <summary>
    /// Admin tạo môn học mới.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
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

    /// <summary>
    /// Admin cập nhật thông tin môn học.
    /// </summary>
    [HttpPut("{id:long}")]
    [Authorize(Roles = "Admin")]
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

    /// <summary>
    /// Admin xóa mềm (Deactivate) một môn học.
    /// </summary>
    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Admin")]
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
