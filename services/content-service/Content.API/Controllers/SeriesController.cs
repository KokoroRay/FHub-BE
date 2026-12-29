using System.Security.Claims;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.Series;
using Content.Application.Features.Commands.Series;
using Content.Application.Features.Queries.Series;
using Content.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

// Controller quản lý chuỗi nội dung (Series) dành cho sinh viên: tạo, quản lý mục con và xem series đã xuất bản
[ApiController]
[Route("api/content/series")]
[Authorize(Roles = "Student")] // Chỉ cho phép sinh viên truy cập các endpoint quản lý Series
[Produces("application/json")]
public sealed class SeriesController(IMediator mediator) : ControllerBase
{
    // Lấy UserId từ claim "sub" của JWT Token
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new SeriesException("UNAUTHORIZED", "A valid subject claim is required.");

    // Lấy UserId tùy chọn (trả về 0 nếu là khách vãng lai chưa đăng nhập)
    private long OptionalUserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0 ? id : 0;

    // Tạo mới một series ở trạng thái nháp (DRAFT)
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<SeriesDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create(
        [FromBody] CreateSeriesRequest request,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new CreateSeriesCommand(UserId, request), ct);
        return CreatedAtAction(nameof(GetById), new { id = result.SeriesId }, OkData(result));
    }

    // Lấy danh sách series có phân trang (mine=true lấy toàn bộ của bản thân; mine=false chỉ lấy series PUBLISHED; cho phép khách xem)
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<SeriesPage>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List(
        [FromQuery] bool    mine       = false,
        [FromQuery] string? search     = null,
        [FromQuery] int     pageNumber = 1,
        [FromQuery] int     pageSize   = 20,
        [FromQuery] string? sortBy     = null,
        CancellationToken ct = default)
    {
        if (mine && OptionalUserId <= 0)
            return Unauthorized();
        var query = new GetSeriesListQuery(OptionalUserId, mine, search, pageNumber, pageSize, sortBy);
        var page  = await mediator.Send(query, ct);
        return Ok(OkData(page));
    }

    // Xem chi tiết một series kèm danh sách các mục đã sắp xếp (người khác/khách chỉ xem được series PUBLISHED)
    [HttpGet("{id:long}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<SeriesDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id, CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetSeriesDetailQuery(OptionalUserId, id), ct);
        return Ok(OkData(result));
    }

    // Cập nhật thông tin metadata của series (tiêu đề, mô tả, ảnh bìa, trạng thái - chỉ tác giả)
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<SeriesDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateSeriesRequest request,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new UpdateSeriesCommand(UserId, id, request), ct);
        return Ok(OkData(result));
    }

    // Thêm một mục nội dung (ARTICLE hoặc WORKFLOW) vào series của tác giả
    [HttpPost("{id:long}/items")]
    [ProducesResponseType(typeof(ApiResponse<SeriesDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddItem(
        long id,
        [FromBody] AddSeriesItemRequest request,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new AddSeriesItemCommand(UserId, id, request), ct);
        return CreatedAtAction(nameof(GetById), new { id }, OkData(result));
    }

    // Xóa một mục nội dung khỏi series theo SeriesItemId (chỉ tác giả)
    [HttpDelete("{id:long}/items/{itemId:long}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveItem(long id, long itemId, CancellationToken ct = default)
    {
        await mediator.Send(new RemoveSeriesItemCommand(UserId, id, itemId), ct);
        return Ok(new ApiResponse<object>(true, "Series item removed successfully.", null));
    }

    // Sắp xếp lại thứ tự toàn bộ các mục trong series một cách nguyên tử (atomic)
    [HttpPut("{id:long}/items/reorder")]
    [ProducesResponseType(typeof(ApiResponse<SeriesDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReorderItems(
        long id,
        [FromBody] ReorderSeriesItemsRequest request,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new ReorderSeriesItemsCommand(UserId, id, request), ct);
        return Ok(OkData(result));
    }

    // Xóa mềm một series (chỉ tác giả sở hữu được phép xóa)
    [HttpDelete("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct = default)
    {
        await mediator.Send(new DeleteSeriesCommand(UserId, id), ct);
        return Ok(new ApiResponse<object>(true, "Series deleted successfully.", null));
    }

    // Đóng gói dữ liệu trả về theo định dạng ApiResponse thành công
    private static ApiResponse<T> OkData<T>(T data) =>
        new(true, "Request completed successfully.", data);
}
