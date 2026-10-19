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
[Route("api/course-nodes")]
[Produces("application/json")]
public class CoursesController : ControllerBase
{
    private readonly IMediator _mediator;

    public CoursesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Lấy danh sách môn học có phân trang.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Student,Alumni,SchoolRepresentative")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CourseDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<CourseDto>>>> GetCourses(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetCoursesQuery(search, isActive, pageNumber, pageSize);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<CourseDto>>.Ok(result, $"Lấy thành công {result.Items.Count} môn học."));
    }

    /// <summary>
    /// Lấy thông tin chi tiết một môn học theo ID.
    /// </summary>
    [HttpGet("{id:long}")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Student,Alumni,SchoolRepresentative")]
    [ProducesResponseType(typeof(ApiResponse<CourseDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CourseDetailDto>>> GetCourseById(
        long id,
        CancellationToken cancellationToken)
    {
        var query = new GetCourseByIdQuery(id);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<CourseDetailDto>.Ok(result, $"Lấy thông tin môn học {id} thành công."));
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
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (long.TryParse(claimVal, out var parsedId))
        {
            return parsedId;
        }
        return null;
    }
}
