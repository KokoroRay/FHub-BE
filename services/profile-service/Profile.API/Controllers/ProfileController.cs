using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Profile.Application.Features.Commands;
using System.Security.Claims;

// ╔══════════════════════════════════════════════════════════════════════════════╗
// ║  PROFILE SERVICE — API CONTROLLER                                           ║
// ║  Tầng: API Layer (Presentation)                                             ║
// ║  Mục đích: Tiếp nhận các HTTP Request từ client, lấy thông tin bảo mật      ║
// ║            (UserId từ JWT Token), khởi tạo Command và gửi cho MediatR.      ║
// ║            Trả về JSON response theo format chuẩn kèm HTTP Status tương ứng.║
// ╚══════════════════════════════════════════════════════════════════════════════╝
namespace Profile.API.Controllers;

/// <summary>
/// Profile Controller — quản lý hồ sơ cá nhân dành cho Student.
/// Tất cả endpoints đều yêu cầu JWT hợp lệ.
/// UserId được lấy trực tiếp từ JWT claim (không từ URL) để đảm bảo bảo mật.
/// </summary>
[ApiController]
[Route("api/profiles")]
[Authorize]
public sealed class ProfilesController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProfilesController(IMediator mediator) => _mediator = mediator;

    /// <summary>Lấy UserId từ JWT claim một cách an toàn.</summary>
    private long GetUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? throw new UnauthorizedAccessException("UserId claim not found in token.");
        return long.Parse(claim);
    }

    // ══════════════════════════════════════════════════════════════════════════
    // GET /api/profiles/{userId}
    // Lấy thông tin public của một user
    // ══════════════════════════════════════════════════════════════════════════
    [HttpGet("{userId:long}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPublicProfile(long userId, CancellationToken cancellationToken)
    {
        var requesterId = User.Identity?.IsAuthenticated == true ? (long?)GetUserId() : null;
        var query = new Profile.Application.Features.Queries.GetPublicProfileQuery(userId, requesterId);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    // ══════════════════════════════════════════════════════════════════════════
    // GET /api/profiles/me/preferences
    // Lấy thông tin cài đặt của user
    // ══════════════════════════════════════════════════════════════════════════
    [HttpGet("me/preferences")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserPreferences(CancellationToken cancellationToken)
    {
        var query = new Profile.Application.Features.Queries.GetUserPreferencesQuery(GetUserId());
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    // ══════════════════════════════════════════════════════════════════════════
    // PUT /api/profiles/me/personal-info
    // Cập nhật thông tin cá nhân: DisplayName, Bio, AvatarUrl, Links
    // ══════════════════════════════════════════════════════════════════════════
    [HttpPut("me/personal-info")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePersonalInfo(
        [FromBody] UpdatePersonalInfoRequest request,
        CancellationToken cancellationToken)
    {
        var resolvedName = !string.IsNullOrWhiteSpace(request.FullName) ? request.FullName : request.DisplayName;
        var command = new UpdatePersonalInfoCommand(
            GetUserId(),
            resolvedName,
            request.Bio,
            request.AvatarUrl,
            request.Links?.Select(l => new LinkRequest(l.PlatformName, l.Url, l.DisplayOrder)).ToList()
                ?? new List<LinkRequest>()
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    // ══════════════════════════════════════════════════════════════════════════
    // PUT /api/profiles/me/academic-info
    // Cập nhật thông tin học thuật: Campus, Major, Semester, GraduationYear
    // ══════════════════════════════════════════════════════════════════════════
    [HttpPut("me/academic-info")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateAcademicInfo(
        [FromBody] UpdateAcademicInfoRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateAcademicInfoCommand(
            GetUserId(),
            request.CampusId,
            request.MajorId,
            request.SpecializationId,
            request.CurrentSemester,
            request.GraduationYear
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    // ══════════════════════════════════════════════════════════════════════════
    // PUT /api/profiles/me/feed-preferences
    // Cập nhật cấu hình thuật toán feed
    // ══════════════════════════════════════════════════════════════════════════
    [HttpPut("me/feed-preferences")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateFeedPreferences(
        [FromBody] UpdateFeedPreferencesRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateFeedPreferencesCommand(GetUserId(), request.FeedPreferenceJson);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    // ══════════════════════════════════════════════════════════════════════════
    // PUT /api/profiles/me/privacy-settings
    // Cập nhật cài đặt quyền riêng tư & công cụ tìm kiếm
    // ══════════════════════════════════════════════════════════════════════════
    [HttpPut("me/privacy-settings")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePrivacySettings(
        [FromBody] UpdatePrivacySettingsRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdatePrivacySettingsCommand(
            GetUserId(),
            request.ProfileVisibility,
            request.AllowSearchEngineIndexing,
            request.ShowVoteHistory,
            request.ShowContributionHistory
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    // ══════════════════════════════════════════════════════════════════════════
    // POST /api/profiles/me/muted-tags
    // Thêm tag vào danh sách bị chặn
    // ══════════════════════════════════════════════════════════════════════════
    [HttpPost("me/muted-tags")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddMutedTag(
        [FromBody] AddMutedTagRequest request,
        CancellationToken cancellationToken)
    {
        var command = new AddMutedTagCommand(GetUserId(), request.SemanticTagId);
        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(AddMutedTag), result);
    }

    // ══════════════════════════════════════════════════════════════════════════
    // DELETE /api/profiles/me/muted-tags/{semanticTagId}
    // Xóa tag khỏi danh sách bị chặn
    // ══════════════════════════════════════════════════════════════════════════
    [HttpDelete("me/muted-tags/{semanticTagId:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveMutedTag(
        long semanticTagId,
        CancellationToken cancellationToken)
    {
        var command = new RemoveMutedTagCommand(GetUserId(), semanticTagId);
        await _mediator.Send(command, cancellationToken);
        return NoContent();
    }

    // ══════════════════════════════════════════════════════════════════════════
    // POST /api/profiles/me/data-export
    // Yêu cầu xuất dữ liệu cá nhân (GDPR Takeout)
    // ══════════════════════════════════════════════════════════════════════════
    [HttpPost("me/data-export")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RequestDataExport(
        [FromBody] CreateDataExportRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateDataExportRequestCommand(GetUserId(), request.ExportFormat);
        var result = await _mediator.Send(command, cancellationToken);
        return Accepted(result); // 202 — yêu cầu đã nhận, đang xử lý nền
    }
}

// ─── Request DTOs (API Input) ─────────────────────────────────────────────────

public sealed record UpdatePersonalInfoRequest(
    string? DisplayName,
    string? FullName,
    string? Bio,
    string? AvatarUrl,
    List<LinkItemRequest>? Links
);

public sealed record LinkItemRequest(string PlatformName, string Url, int DisplayOrder = 0);

public sealed record UpdateAcademicInfoRequest(
    long? CampusId,
    long? MajorId,
    long? SpecializationId,
    short? CurrentSemester,
    short? GraduationYear
);

public sealed record UpdateFeedPreferencesRequest(string FeedPreferenceJson);

public sealed record UpdatePrivacySettingsRequest(
    string ProfileVisibility,
    bool AllowSearchEngineIndexing,
    bool ShowVoteHistory,
    bool ShowContributionHistory
);

public sealed record AddMutedTagRequest(long SemanticTagId);

public sealed record CreateDataExportRequest(string ExportFormat = "JSON");
