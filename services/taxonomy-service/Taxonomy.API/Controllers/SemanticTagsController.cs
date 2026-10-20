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

/// <summary>
/// Semantic Tag Management endpoints (Taxonomy Service - FE-18 / UC31 / WBS 18).
/// Quản lý danh mục thẻ ngữ nghĩa (Semantic Tags).
/// </summary>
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

    /// <summary>
    /// WBS 18.2 / UC31.2: Xem danh sách các thẻ ngữ nghĩa có phân trang, tìm kiếm và bộ lọc.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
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

    /// <summary>
    /// Xem thông tin chi tiết một thẻ ngữ nghĩa kèm số lượt sử dụng.
    /// </summary>
    [HttpGet("{id:long}")]
    [AllowAnonymous]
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

    /// <summary>
    /// WBS 18.1 / UC31.1: Tạo mới một thẻ ngữ nghĩa (Admin, Community Moderator).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")]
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

    /// <summary>
    /// WBS 18.3 / UC31.3: Chỉnh sửa thông tin thẻ ngữ nghĩa (Admin, Community Moderator).
    /// </summary>
    [HttpPut("{id:long}")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")]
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

    /// <summary>
    /// WBS 18.4 / UC31.4: Gộp các thẻ ngữ nghĩa nguồn vào thẻ đích (Admin, Community Moderator) theo nghiệp vụ BR-56.
    /// </summary>
    [HttpPost("merge")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")]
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

    /// <summary>
    /// WBS 18.5 / UC31.5: Vô hiệu hóa / Xóa mềm thẻ ngữ nghĩa (Admin, Community Moderator).
    /// </summary>
    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator")]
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
