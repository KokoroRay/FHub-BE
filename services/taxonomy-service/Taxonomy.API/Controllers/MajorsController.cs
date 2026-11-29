using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Application.Features.Majors.Commands.AddCourseToSemester;
using Taxonomy.Application.Features.Majors.Commands.CreateMajor;
using Taxonomy.Application.Features.Majors.Commands.DeleteMajor;
using Taxonomy.Application.Features.Majors.Commands.RemoveCourseFromSemester;
using Taxonomy.Application.Features.Majors.Commands.UpdateMajor;
using Taxonomy.Application.Features.Majors.Queries.GetMajorByCode;
using Taxonomy.Application.Features.Majors.Queries.GetMajorById;
using Taxonomy.Application.Features.Majors.Queries.GetMajorsList;

namespace Taxonomy.API.Controllers;

// Controller quản lý danh mục ngành học (Major) và cấu trúc khung chương trình 9 học kỳ
[ApiController]
[Route("api/majors")]
[Produces("application/json")]
public class MajorsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<MajorsController> _logger;

    public MajorsController(IMediator mediator, ILogger<MajorsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    // Tạo mới một ngành học
    [HttpPost]
    [Authorize(Roles = "Admin")] // Chỉ Admin mới có quyền tạo ngành học
    [ProducesResponseType(typeof(ApiResponse<MajorDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateMajorRequest request,
        CancellationToken cancellationToken = default)
    {
        var command = new CreateMajorCommand(
            request.MajorCode,
            request.MajorName,
            request.Description,
            request.IsActive
        );

        var result = await _mediator.Send(command, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.MajorId },
            ApiResponse<MajorDto>.Created(result, "Major created successfully."));
    }

    // Lấy danh sách ngành học có phân trang, tìm kiếm và lọc trạng thái hoạt động
    [HttpGet]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator,Student,Alumni,SchoolRepresentative")] // Cho phép người dùng đã đăng nhập có vai trò hợp lệ tra cứu
    [ProducesResponseType(typeof(ApiResponse<PagedResult<MajorDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetList(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetMajorsListQuery(
            PageNumber: pageNumber,
            PageSize: pageSize,
            SearchTerm: search,
            IsActive: isActive
        );

        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<MajorDto>>.Ok(result, $"Retrieved {result.TotalCount} major(s)."));
    }

    // Xem chi tiết ngành học theo Id (gồm cơ sở liên kết, chương trình đào tạo và ma trận 9 học kỳ)
    [HttpGet("{id:long}")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator,Student,Alumni,SchoolRepresentative")] // Cho phép người dùng đã đăng nhập có vai trò hợp lệ tra cứu
    [ProducesResponseType(typeof(ApiResponse<MajorDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        long id,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetMajorByIdQuery(id), cancellationToken);
        return Ok(ApiResponse<MajorDetailDto>.Ok(result, "Major details retrieved successfully."));
    }

    // Xem chi tiết ngành học theo mã ngành (ví dụ: 'SE', 'IA') kèm ma trận 9 học kỳ và môn tiên quyết
    [HttpGet("code/{code}")]
    [HttpGet("{code}")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator,Student,Alumni,SchoolRepresentative")] // Cho phép người dùng đã đăng nhập có vai trò hợp lệ tra cứu
    [ProducesResponseType(typeof(ApiResponse<MajorDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCode(
        string code,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetMajorByCodeQuery(code), cancellationToken);
        return Ok(ApiResponse<MajorDetailDto>.Ok(result, "Major details retrieved successfully."));
    }

    // Cập nhật thông tin ngành học theo Id (không thay đổi mã ngành MajorCode)
    [HttpPut("{id:long}")]
    [Authorize(Roles = "Admin")] // Chỉ Admin mới có quyền cập nhật ngành học
    [ProducesResponseType(typeof(ApiResponse<MajorDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateMajorRequest request,
        CancellationToken cancellationToken = default)
    {
        var command = new UpdateMajorCommand(
            id,
            request.MajorName,
            request.Description,
            request.IsActive
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<MajorDto>.Ok(result, "Major updated successfully."));
    }

    // Xóa ngành học theo Id (trả 409 Conflict nếu vẫn còn liên kết với cơ sở hoặc chương trình đào tạo)
    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Admin")] // Chỉ Admin mới có quyền xóa ngành học
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        long id,
        CancellationToken cancellationToken = default)
    {
        await _mediator.Send(new DeleteMajorCommand(id), cancellationToken);
        return Ok(ApiResponse.Ok("Major deleted successfully."));
    }

    // Thêm hoặc gắn môn học vào một học kỳ cụ thể trong chương trình đào tạo của ngành
    [HttpPost("{id:long}/curriculum-courses")]
    [Authorize(Roles = "Admin")] // Chỉ Admin mới có quyền chỉnh sửa khung chương trình
    [ProducesResponseType(typeof(ApiResponse<MajorDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddCourseToSemester(
        long id,
        [FromBody] AddCourseToSemesterRequest request,
        CancellationToken cancellationToken = default)
    {
        var command = new AddCourseToSemesterCommand(
            MajorId: id,
            SemesterNumber: request.SemesterNumber,
            CourseCode: request.CourseCode,
            CourseTitle: request.CourseTitle,
            Credits: request.Credits,
            Prerequisites: request.Prerequisites,
            IsMandatory: request.IsMandatory
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<MajorDetailDto>.Ok(result, $"Added course '{request.CourseCode}' to Semester {request.SemesterNumber}."));
    }

    // Gỡ môn học khỏi một học kỳ trong chương trình đào tạo của ngành
    [HttpDelete("{id:long}/curriculum-courses/{courseCode}")]
    [Authorize(Roles = "Admin")] // Chỉ Admin mới có quyền chỉnh sửa khung chương trình
    [ProducesResponseType(typeof(ApiResponse<MajorDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveCourseFromSemester(
        long id,
        string courseCode,
        [FromQuery] short semester = 1,
        CancellationToken cancellationToken = default)
    {
        var command = new RemoveCourseFromSemesterCommand(
            MajorId: id,
            SemesterNumber: semester,
            CourseCode: courseCode
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<MajorDetailDto>.Ok(result, $"Removed course '{courseCode}' from Semester {semester}."));
    }
}
