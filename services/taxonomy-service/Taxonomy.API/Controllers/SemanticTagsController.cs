using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.SemanticTags;
using Taxonomy.Application.Features.SemanticTags.Commands.CreateSemanticTag;
using Taxonomy.Application.Features.SemanticTags.Commands.DeleteSemanticTag;
using Taxonomy.Application.Features.SemanticTags.Commands.MergeSemanticTags;
using Taxonomy.Application.Features.SemanticTags.Commands.UpdateSemanticTag;
using Taxonomy.Application.Features.SemanticTags.Queries.GetSemanticTagById;
using Taxonomy.Application.Features.SemanticTags.Queries.GetSemanticTags;

namespace Taxonomy.API.Controllers;

/*
 * LUỒNG DỮ LIỆU SEMANTIC TAGS CONTROLLER (TỪ TRÊN XUỐNG DƯỚI):
 * 1. Nhận HTTP request từ Client/Ingress (`/api/semantic-tags`, `/api/taxonomy/semantic-tags`) sau khi qua Middleware/Auth.
 * 2. Bind tham số query/body (tạo, sửa, xóa, gộp `MergeSemanticTagsCommand`, ...) -> gửi qua `_mediator.Send(...)`.
 * 3. Tầng Application Handler kiểm tra hợp lệ và gọi `ISemanticTagRepository` (`SemanticTagRepository.cs`) thao tác với PostgreSQL (schema `"Taxonomy"`).
 * 4. Nhận kết quả `ApiResponse<T>` từ Handler và trả HTTP response về lại Client.
 */

// Controller quản lý danh mục thẻ ngữ nghĩa (Semantic Tags)
[ApiController]
[Route("api/semantic-tags")]
[Route("api/taxonomy/semantic-tags")]
[Produces("application/json")]
public class SemanticTagsController : ControllerBase
{
    private readonly IMediator _mediator;

    public SemanticTagsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // Lấy danh sách thẻ ngữ nghĩa có phân trang, tìm kiếm, lọc trạng thái/AI và sắp xếp
    [HttpGet]
    [AllowAnonymous] // Cho phép tra cứu công khai danh sách thẻ ngữ nghĩa
    [ProducesResponseType(typeof(ApiResponse<PagedResult<SemanticTagDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<SemanticTagDto>>>> GetTags(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] bool? isAiGenerated,
        [FromQuery] string? sortBy,
        [FromQuery] string? sortDir,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetSemanticTagsQuery(search, status, isAiGenerated, sortBy, sortDir, pageNumber, pageSize);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<SemanticTagDto>>.Ok(result, $"Lấy thành công {result.Items.Count} thẻ ngữ nghĩa."));
    }

    // Xem chi tiết một thẻ ngữ nghĩa kèm số lượt sử dụng
    [HttpGet("{id:long}")]
    [AllowAnonymous] // Cho phép xem công khai chi tiết thẻ ngữ nghĩa
    [ProducesResponseType(typeof(ApiResponse<SemanticTagDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SemanticTagDetailDto>>> GetTagById(
        long id,
        CancellationToken cancellationToken = default)
    {
        var query = new GetSemanticTagByIdQuery(id);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<SemanticTagDetailDto>.Ok(result, $"Lấy thông tin thẻ {id} thành công."));
    }

    // Tạo mới một thẻ ngữ nghĩa
    [HttpPost]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")] // Chỉ Admin và Moderator được tạo thẻ
    [ProducesResponseType(typeof(ApiResponse<SemanticTagDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<SemanticTagDto>>> CreateTag(
        [FromBody] CreateSemanticTagRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        var command = new CreateSemanticTagCommand(
            TagName: request.TagName,
            Description: request.Description,
            IsAiGenerated: request.IsAiGenerated ?? false,
            Status: request.Status ?? "ACTIVE",
            CreatedByUserId: userId
        );

        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(
            nameof(GetTagById),
            new { id = result.SemanticTagId },
            ApiResponse<SemanticTagDto>.Created(result, "Tạo thẻ ngữ nghĩa mới thành công."));
    }

    // Cập nhật thông tin thẻ ngữ nghĩa theo Id
    [HttpPut("{id:long}")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")] // Chỉ Admin và Moderator được sửa thẻ
    [ProducesResponseType(typeof(ApiResponse<SemanticTagDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<SemanticTagDto>>> UpdateTag(
        long id,
        [FromBody] UpdateSemanticTagRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        var command = new UpdateSemanticTagCommand(
            SemanticTagId: id,
            TagName: request.TagName,
            Description: request.Description,
            Status: request.Status,
            UpdatedByUserId: userId
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<SemanticTagDto>.Ok(result, "Cập nhật thẻ ngữ nghĩa thành công."));
    }

    // Gộp các thẻ ngữ nghĩa nguồn vào thẻ đích theo nghiệp vụ BR-56
    [HttpPost("merge")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")] // Chỉ Admin và Moderator được gộp thẻ
    [ProducesResponseType(typeof(ApiResponse<MergeSemanticTagsResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<MergeSemanticTagsResultDto>>> MergeTags(
        [FromBody] MergeSemanticTagsRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        var command = new MergeSemanticTagsCommand(
            DestinationTagId: request.DestinationTagId,
            SourceTagIds: request.SourceTagIds,
            PerformedByUserId: userId
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<MergeSemanticTagsResultDto>.Ok(result, result.Message));
    }

    // Vô hiệu hóa / xóa mềm thẻ ngữ nghĩa theo Id
    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")] // Chỉ Admin và Moderator được xóa mềm thẻ
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> DeleteTag(
        long id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        var command = new DeleteSemanticTagCommand(id, userId);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    // Lấy Id tài khoản vận hành từ JWT claims hoặc header; ném lỗi nếu không hợp lệ
    private long? GetCurrentUserId()
    {
        var sub = User.FindFirst("sub")?.Value 
                  ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                  ?? Request.Headers["X-User-Id"].FirstOrDefault()
                  ?? Request.Headers["X-Staff-Id"].FirstOrDefault();

        if (long.TryParse(sub, out var parsedId) && parsedId > 0)
        {
            return parsedId;
        }

        throw new UnauthorizedAccessException("Yêu cầu xác thực tài khoản vận hành hợp lệ.");
    }
}
