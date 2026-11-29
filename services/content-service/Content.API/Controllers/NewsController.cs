using System.Globalization;
using System.Security.Claims;
using Content.Application.DTOs.Articles;
using Content.Application.Features.Commands.News;
using Content.Application.Features.Queries.News;
using Content.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

[ApiController]
[Route("api/content/news")]
// Chỉ cho phép SchoolRepresentative truy cập các endpoint thay đổi dữ liệu (POST, PUT, DELETE)
[Authorize(Roles = "SchoolRepresentative")]
[RequestSizeLimit(1_048_576)] // Giới hạn request tối đa 1MiB để chống spam payload lớn
public sealed class NewsController(IMediator mediator) : ControllerBase
{
    // Lấy StaffId từ claim "sub" của JWT Token. Bắt buộc phải có khi thao tác dữ liệu.
    private long StaffId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new ArticleException("UNAUTHORIZED", "A valid subject claim is required.");
    
    // Thử lấy StaffId nếu có (dành cho các request GET cho phép ẩn danh nhưng nếu có login thì trả thêm dữ liệu DRAFT của mình).
    private long? TryGetStaffId() => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0 ? id : null;

    [HttpPost]
    // Tạo một tin tức mới. Người gọi phải là SchoolRepresentative.
    public async Task<IActionResult> Create(ArticleRequest request, CancellationToken ct)
    {
        var article = await mediator.Send(new CreateNewsCommand(StaffId, request), ct);
        SetEtag(article.Version); // Etag dùng để chống ghi đè dữ liệu đồng thời
        return CreatedAtAction(nameof(Get), new { id = article.ArticleId }, OkData(article));
    }

    [HttpPut("{id:long}")]
    // Sửa tin tức. Đòi hỏi If-Match header chứa Etag (phiên bản dữ liệu cũ) để đảm bảo không bị xung đột.
    public async Task<IActionResult> Update(long id, ArticleRequest request, CancellationToken ct)
    {
        var article = await mediator.Send(new UpdateNewsCommand(StaffId, id, RequiredVersion(), request), ct);
        SetEtag(article.Version);
        return Ok(OkData(article));
    }

    [HttpDelete("{id:long}")]
    // Xóa mềm tin tức. Chỉ chính tác giả mới có quyền xóa.
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await mediator.Send(new DeleteNewsCommand(StaffId, id, RequiredVersion()), ct);
        return Ok(new ApiResponse<object>(true, "News deleted.", null));
    }

    [HttpGet("{id:long}")]
    [AllowAnonymous] // Cho phép tất cả mọi người đọc tin tức (kể cả khách chưa đăng nhập)
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        var article = await mediator.Send(new GetNewsItemQuery(TryGetStaffId(), id), ct);
        SetEtag(article.Version);
        return Ok(OkData(article));
    }

    [HttpGet]
    [AllowAnonymous] // Cho phép tìm kiếm/lấy danh sách tin tức công khai
    public async Task<IActionResult> List(CancellationToken ct, [FromQuery] string? search = null,
        [FromQuery] long? semanticTagId = null,
        [FromQuery] bool mine = false, [FromQuery] string? status = null,
        [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
        => Ok(OkData(await mediator.Send(new GetNewsListQuery(TryGetStaffId(), search,
            semanticTagId, mine, status, pageNumber, pageSize), ct)));

    // Gắn phiên bản dữ liệu vào header ETag của response
    private void SetEtag(uint version) => Response.Headers.ETag = $"\"{version}\"";

    // Đọc và kiểm tra tính hợp lệ của phiên bản ETag từ header If-Match
    private uint RequiredVersion()
    {
        var value = Request.Headers.IfMatch.ToString();
        if (string.IsNullOrEmpty(value)) throw new ArticleException("PRECONDITION_REQUIRED", "Send the news ETag in If-Match.");
        if (value.Length < 3 || value[0] != '"' || value[^1] != '"'
            || !uint.TryParse(value[1..^1], NumberStyles.None, CultureInfo.InvariantCulture, out var version) || version == 0)
            throw new ArticleException("INVALID_VERSION", "If-Match must contain one quoted numeric news version.");
        return version;
    }

    // Đóng gói dữ liệu trả về theo định dạng ApiResponse thành công
    private static ApiResponse<T> OkData<T>(T data) => new(true, "Request completed successfully.", data);
}
