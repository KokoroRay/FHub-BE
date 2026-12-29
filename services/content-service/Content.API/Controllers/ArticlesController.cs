using System.Globalization;
using System.Security.Claims;
using Content.Application.DTOs.Articles;
using Content.Application.Features.Commands.Articles;
using Content.Application.Features.Queries.Articles;
using Content.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

// Controller quản lý bài viết (Article) của sinh viên và đại diện trường
[ApiController]
[Route("api/content/articles")]
[Authorize(Policy = "StudentOrRep")] // Yêu cầu vai trò Student hoặc SchoolRepresentative
[RequestSizeLimit(1_048_576)] // Giới hạn request tối đa 1MiB để chống spam payload lớn
public sealed class ArticlesController(IMediator mediator) : ControllerBase
{
    // Lấy UserId từ claim "sub" của JWT Token
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new ArticleException("UNAUTHORIZED", "A valid subject claim is required.");

    // Lấy UserId tùy chọn (trả về 0 nếu là khách vãng lai chưa đăng nhập)
    private long OptionalUserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0 ? id : 0;

    // Tạo bài viết mới và gắn ETag phiên bản đầu tiên
    [HttpPost]
    public async Task<IActionResult> Create(ArticleRequest request, CancellationToken ct)
    {
        var article = await mediator.Send(new CreateArticleCommand(UserId, request), ct);
        SetEtag(article.Version); // ETag dùng để chống ghi đè đồng thời
        return CreatedAtAction(nameof(Get), new { id = article.ArticleId }, OkData(article));
    }

    // Cập nhật bài viết (bắt buộc gửi ETag cũ qua header If-Match để tránh xung đột)
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, ArticleRequest request, CancellationToken ct)
    {
        var article = await mediator.Send(new UpdateArticleCommand(UserId, id, RequiredVersion(), request), ct);
        SetEtag(article.Version);
        return Ok(OkData(article));
    }

    // Xóa mềm bài viết (yêu cầu header If-Match khớp phiên bản hiện tại)
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await mediator.Send(new DeleteArticleCommand(UserId, id, RequiredVersion()), ct);
        return Ok(new ApiResponse<object>(true, "Article deleted.", null));
    }

    // Xem chi tiết một bài viết theo ID (cho phép khách xem bài đã xuất bản)
    [HttpGet("{id:long}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        var article = await mediator.Send(new GetArticleQuery(OptionalUserId, id), ct);
        SetEtag(article.Version);
        return Ok(OkData(article));
    }

    // Lấy danh sách bài viết có phân trang và bộ lọc tìm kiếm, tác giả, tag, trạng thái (cho phép khách xem)
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> List(CancellationToken ct, [FromQuery] string? search = null,
        [FromQuery] long? authorUserId = null, [FromQuery] long? semanticTagId = null,
        [FromQuery] bool mine = false, [FromQuery] string? status = null,
        [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
    {
        if (mine && OptionalUserId <= 0)
            return Unauthorized();
        return Ok(OkData(await mediator.Send(new GetArticlesQuery(OptionalUserId, search, authorUserId,
            semanticTagId, mine, status, pageNumber, pageSize), ct)));
    }

    // Gắn phiên bản dữ liệu vào header ETag của response
    private void SetEtag(uint version) => Response.Headers.ETag = $"\"{version}\"";

    // Đọc và kiểm tra tính hợp lệ của phiên bản ETag từ header If-Match
    private uint RequiredVersion()
    {
        var value = Request.Headers.IfMatch.ToString();
        if (string.IsNullOrEmpty(value)) throw new ArticleException("PRECONDITION_REQUIRED", "Send the article ETag in If-Match.");
        if (value.Length < 3 || value[0] != '"' || value[^1] != '"'
            || !uint.TryParse(value[1..^1], NumberStyles.None, CultureInfo.InvariantCulture, out var version) || version == 0)
            throw new ArticleException("INVALID_VERSION", "If-Match must contain one quoted numeric article version.");
        return version;
    }

    // Đóng gói dữ liệu trả về theo định dạng ApiResponse thành công
    private static ApiResponse<T> OkData<T>(T data) => new(true, "Request completed successfully.", data);
}
