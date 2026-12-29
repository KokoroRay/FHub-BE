using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Profile.Application.Features.Commands;
using System.Security.Claims;

namespace Profile.API.Controllers;

// Controller quản lý hồ sơ cá nhân, cài đặt, tag bị chặn và xuất dữ liệu của người dùng
[ApiController]
[Route("api/profiles")]
[Authorize] // Mặc định yêu cầu JWT hợp lệ; UserId được lấy trực tiếp từ token để đảm bảo bảo mật
public sealed class ProfilesController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProfilesController(IMediator mediator) => _mediator = mediator;

    // Lấy UserId từ claim NameIdentifier hoặc "sub" của JWT Token
    private long GetUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? throw new UnauthorizedAccessException("UserId claim not found in token.");
        return long.Parse(claim);
    }

    // Lấy UserId tùy chọn (trả về null nếu là khách vãng lai chưa đăng nhập)
    private long? TryGetUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");
        return long.TryParse(claim, out var id) && id > 0 ? id : null;
    }

    [HttpGet("{userId:long}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    // Lấy thông tin hồ sơ công khai của một người dùng theo userId (cho phép khách xem hồ sơ PUBLIC)
    public async Task<IActionResult> GetPublicProfile(long userId, CancellationToken cancellationToken)
    {
        var requesterId = TryGetUserId();
        var query = new Profile.Application.Features.Queries.GetPublicProfileQuery(userId, requesterId);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("me/preferences")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    // Lấy thông tin cài đặt quyền riêng tư và cấu hình feed của người dùng hiện tại
    public async Task<IActionResult> GetUserPreferences(CancellationToken cancellationToken)
    {
        var query = new Profile.Application.Features.Queries.GetUserPreferencesQuery(GetUserId());
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    [HttpPut("me/personal-info")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    // Cập nhật thông tin cá nhân: tên hiển thị, bio, avatar và danh sách liên kết mạng xã hội
    public async Task<IActionResult> UpdatePersonalInfo(
        [FromBody] UpdatePersonalInfoRequest request,
        CancellationToken cancellationToken)
    {
        // Ưu tiên FullName nếu có, ngược lại dùng DisplayName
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

    [HttpPut("me/academic-info")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    // Cập nhật thông tin học thuật: cơ sở (Campus), ngành học, chuyên ngành, học kỳ và năm tốt nghiệp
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

    [HttpPut("me/feed-preferences")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    // Cập nhật cấu hình cá nhân hóa thuật toán feed dưới dạng JSON
    public async Task<IActionResult> UpdateFeedPreferences(
        [FromBody] UpdateFeedPreferencesRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateFeedPreferencesCommand(GetUserId(), request.FeedPreferenceJson);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    [HttpPut("me/privacy-settings")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    // Cập nhật cài đặt quyền riêng tư và cho phép công cụ tìm kiếm lập chỉ mục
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

    [HttpPost("me/muted-tags")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    // Thêm một SemanticTag vào danh sách bị chặn trên feed của người dùng
    public async Task<IActionResult> AddMutedTag(
        [FromBody] AddMutedTagRequest request,
        CancellationToken cancellationToken)
    {
        var command = new AddMutedTagCommand(GetUserId(), request.SemanticTagId);
        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(AddMutedTag), result);
    }

    [HttpDelete("me/muted-tags/{semanticTagId:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    // Gỡ bỏ một SemanticTag khỏi danh sách bị chặn của người dùng
    public async Task<IActionResult> RemoveMutedTag(
        long semanticTagId,
        CancellationToken cancellationToken)
    {
        var command = new RemoveMutedTagCommand(GetUserId(), semanticTagId);
        await _mediator.Send(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("me/data-export")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    // Gửi yêu cầu xuất dữ liệu cá nhân (GDPR Takeout), trả về 202 để xử lý nền
    public async Task<IActionResult> RequestDataExport(
        [FromBody] CreateDataExportRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateDataExportRequestCommand(GetUserId(), request.ExportFormat);
        var result = await _mediator.Send(command, cancellationToken);
        return Accepted(result); // 202 — yêu cầu đã nhận, đang xử lý nền
    }
}

// Payload yêu cầu cập nhật thông tin cá nhân
public sealed record UpdatePersonalInfoRequest(
    string? DisplayName,
    string? FullName,
    string? Bio,
    string? AvatarUrl,
    List<LinkItemRequest>? Links
);

// Payload đại diện cho một liên kết mạng xã hội trong yêu cầu cập nhật
public sealed record LinkItemRequest(string PlatformName, string Url, int DisplayOrder = 0);

// Payload yêu cầu cập nhật thông tin học thuật
public sealed record UpdateAcademicInfoRequest(
    long? CampusId,
    long? MajorId,
    long? SpecializationId,
    short? CurrentSemester,
    short? GraduationYear
);

// Payload yêu cầu cập nhật cấu hình feed dạng JSON
public sealed record UpdateFeedPreferencesRequest(string FeedPreferenceJson);

// Payload yêu cầu cập nhật cài đặt quyền riêng tư
public sealed record UpdatePrivacySettingsRequest(
    string ProfileVisibility,
    bool AllowSearchEngineIndexing,
    bool ShowVoteHistory,
    bool ShowContributionHistory
);

// Payload yêu cầu thêm tag bị chặn
public sealed record AddMutedTagRequest(long SemanticTagId);

// Payload yêu cầu xuất dữ liệu cá nhân (mặc định định dạng JSON)
public sealed record CreateDataExportRequest(string ExportFormat = "JSON");
