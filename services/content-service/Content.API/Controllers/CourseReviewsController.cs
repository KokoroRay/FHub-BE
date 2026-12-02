using System.Security.Claims;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.CourseReviews;
using Content.Application.Features.Commands.CourseReviews;
using Content.Application.Features.Queries.CourseReviews;
using Content.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

/*
 * LUỒNG DỮ LIỆU COURSE REVIEWS CONTROLLER (TỪ TRÊN XUỐNG DƯỚI):
 * 1. Nhận HTTP request từ Client/Ingress (`/api/content/course-reviews...`) sau khi qua Exception/CORS/JWT Auth middleware.
 * 2. Trích xuất `UserId` (từ claim `sub`), `IsPrivileged` và bind query/body (`CreateCourseReviewRequest`, `UpdateCourseReviewRequest`, ...).
 * 3. Đóng gói thành MediatR Command (`CourseReviewCommands.cs`) hoặc Query (`CourseReviewQueries.cs`) rồi gửi qua `mediator.Send(...)`.
 * 4. Nhận DTO/Page từ Handler -> bọc trong `ApiResponse<T>` và trả HTTP status (`201`/`200`) về lại Client.
 */

// Controller quản lý đánh giá môn học (Course Review)
[ApiController]
[Route("api/content/course-reviews")]
public sealed class CourseReviewsController(IMediator mediator) : ControllerBase
{
    // Lấy UserId bắt buộc từ claim "sub" của JWT Token
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new CourseReviewException("UNAUTHORIZED", "A valid subject claim is required.");

    // Lấy UserId tùy chọn cho các endpoint công khai
    private long? OptionalUserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0 ? id : null;

    // Kiểm tra người dùng có quyền quản trị (Admin hoặc CommunityModerator) không
    private bool IsPrivileged => User.IsInRole("Admin") || User.IsInRole("CommunityModerator");

    // Tạo bài đánh giá môn học mới
    [HttpPost]
    [Authorize(Roles = "Student,Alumni,SchoolRepresentative,CommunityModerator,Admin")] // Cho phép người dùng đã đăng nhập có vai trò hợp lệ tạo đánh giá
    public async Task<IActionResult> Create([FromBody] CreateCourseReviewRequest request, CancellationToken ct)
    {
        var command = new CreateCourseReviewCommand(UserId, request);
        var result = await mediator.Send(command, ct);
        return CreatedAtAction(nameof(Get), new { id = result.CourseReviewId }, OkData(result));
    }

    // Lấy danh sách đánh giá môn học có lọc theo môn học, học kỳ, điểm đánh giá, tag và tìm kiếm
    [HttpGet]
    [AllowAnonymous] // Cho phép xem công khai danh sách đánh giá môn học
    public async Task<IActionResult> List(
        [FromQuery] long? courseId = null,
        [FromQuery] string? semesterCode = null,
        [FromQuery] short? academicYear = null,
        [FromQuery] short? minRating = null,
        [FromQuery] short? maxRating = null,
        [FromQuery] long? semanticTagId = null,
        [FromQuery] bool mine = false,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = new GetCourseReviewsListQuery(
            OptionalUserId,
            courseId,
            semesterCode,
            academicYear,
            minRating,
            maxRating,
            semanticTagId,
            mine,
            search,
            sortBy,
            pageNumber,
            pageSize);

        var page = await mediator.Send(query, ct);
        return Ok(OkData(page));
    }

    // Xem chi tiết một đánh giá môn học theo ID
    [HttpGet("{id:long}")]
    [AllowAnonymous] // Cho phép xem công khai chi tiết đánh giá
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetCourseReviewDetailQuery(OptionalUserId, id, IsPrivileged), ct);
        return Ok(OkData(result));
    }

    // Cập nhật đánh giá môn học (chỉ tác giả hoặc quản trị viên)
    [HttpPut("{id:long}")]
    [Authorize] // Yêu cầu đăng nhập
    public async Task<IActionResult> Update(long id, [FromBody] UpdateCourseReviewRequest request, CancellationToken ct)
    {
        var command = new UpdateCourseReviewCommand(UserId, id, request, IsPrivileged);
        var result = await mediator.Send(command, ct);
        return Ok(OkData(result));
    }

    // Xóa mềm đánh giá môn học (chỉ tác giả hoặc quản trị viên)
    [HttpDelete("{id:long}")]
    [Authorize] // Yêu cầu đăng nhập
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await mediator.Send(new DeleteCourseReviewCommand(UserId, id, IsPrivileged), ct);
        return Ok(new ApiResponse<object>(true, "Course review deleted successfully.", null));
    }

    // Đóng gói dữ liệu trả về theo định dạng ApiResponse thành công
    private static ApiResponse<T> OkData<T>(T data) => new(true, "Request completed successfully.", data);
}
