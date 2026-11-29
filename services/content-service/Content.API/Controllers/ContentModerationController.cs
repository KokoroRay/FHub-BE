using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.Moderation;
using Content.Application.Interfaces;
using Content.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

// Controller xử lý kiểm duyệt nội dung tự động, hàng đợi duyệt bài và kháng cáo tạm giữ
[ApiController]
[Route("api/content/moderation")]
public sealed class ContentModerationController : ControllerBase
{
    private readonly IContentModerationService _moderationService;

    public ContentModerationController(IContentModerationService moderationService)
    {
        _moderationService = moderationService;
    }

    // Lấy UserId từ claim "sub" của JWT Token
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new ArticleException("UNAUTHORIZED", "A valid user token is required.");

    // Lấy StaffId của người kiểm duyệt (ưu tiên claim "staff_id", fallback sang "sub")
    private long StaffId =>
        (long.TryParse(User.FindFirstValue("staff_id"), out var sid) && sid > 0) ? sid :
        (long.TryParse(User.FindFirstValue("sub"), out var uid) && uid > 0) ? uid :
        throw new ArticleException("UNAUTHORIZED", "A valid operator token is required.");

    // Kiểm tra người gọi có quyền vận hành kiểm duyệt (Admin, Moderator, Staff hoặc email nội bộ @fhub.com.vn)
    private bool IsAuthorizedOperator()
    {
        // 1. Kiểm tra theo Role chuẩn của ASP.NET Core
        if (User.IsInRole("Admin") ||
            User.IsInRole("CommunityModerator") ||
            User.IsInRole("Moderator") ||
            User.IsInRole("Staff") ||
            User.IsInRole("SchoolRepresentative"))
        {
            return true;
        }

        // 2. Kiểm tra trực tiếp các claim role thô trong JWT
        var roles = User.FindAll("role")
            .Concat(User.FindAll(ClaimTypes.Role))
            .Select(c => c.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (roles.Contains("Admin") ||
            roles.Contains("CommunityModerator") ||
            roles.Contains("Moderator") ||
            roles.Contains("Staff") ||
            roles.Contains("SchoolRepresentative"))
        {
            return true;
        }

        // 3. Kiểm tra các claim đánh dấu tài khoản nhân sự (staff)
        if (User.HasClaim(c => c.Type == "is_staff" && c.Value == "true") ||
            User.HasClaim(c => c.Type == "staff_code") ||
            User.HasClaim(c => c.Type == "staff_id"))
        {
            return true;
        }

        // 4. Kiểm tra theo tên miền email quản trị nội bộ
        var email = User.FindFirstValue("email") ?? User.FindFirstValue(ClaimTypes.Email);
        if (!string.IsNullOrWhiteSpace(email) && (email.EndsWith("@fhub.com.vn", StringComparison.OrdinalIgnoreCase) || email.Equals("admin@fhub.com.vn", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return false;
    }

    // Quét nhanh 2 tầng (heuristic + AI) cho văn bản hoặc nội dung bài đăng
    [HttpPost("scan")]
    [Authorize] // Yêu cầu người dùng đã đăng nhập
    [ProducesResponseType(typeof(ApiResponse<ContentScanResult>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ScanContent([FromBody] ContentScanRequest request, CancellationToken ct)
    {
        var effectiveRequest = request with { AuthorUserId = UserId };
        var result = await _moderationService.ScanAndModerateAsync(effectiveRequest, ct);
        return Ok(new ApiResponse<ContentScanResult>(true, "Scan completed successfully.", result));
    }

    // Người dùng gửi yêu cầu kháng cáo cho bài đăng bị tạm giữ trong thời hạn 3 ngày
    [HttpPost("appeal")]
    [Authorize] // Yêu cầu đăng nhập
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SubmitAppeal([FromBody] SubmitAppealRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.AppealReason))
        {
            return BadRequest(new ApiResponse<bool>(false, "Lý do kháng cáo không được để trống.", false));
        }

        var result = await _moderationService.SubmitAppealAsync(UserId, request, ct);
        return Ok(new ApiResponse<bool>(true, "Yêu cầu kháng cáo của bạn đã được gửi tới Ban quản trị.", result));
    }

    // Người dùng xem danh sách các nội dung của chính mình đang bị tạm giữ hoặc chờ duyệt
    [HttpGet("my-quarantine")]
    [Authorize] // Yêu cầu đăng nhập
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyQuarantinedItems(CancellationToken ct)
    {
        var items = await _moderationService.GetUserQuarantinedItemsAsync(UserId, ct);
        return Ok(new ApiResponse<object>(true, $"Tìm thấy {items.Count} nội dung trong danh sách tạm giữ.", items));
    }

    // Ban quản trị (Admin/Moderator/Staff) xem hàng đợi kiểm duyệt và khiếu nại
    [HttpGet("queue")]
    [Authorize] // Yêu cầu đăng nhập và kiểm tra quyền vận hành bên trong action
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetModerationQueue([FromQuery] string? status = null, CancellationToken ct = default)
    {
        if (!IsAuthorizedOperator())
        {
            return Forbid();
        }

        var items = await _moderationService.GetModerationQueueAsync(status, ct);
        return Ok(new ApiResponse<object>(true, $"Lấy thành công {items.Count} mục cần kiểm duyệt.", items));
    }

    // Ban quản trị đưa ra quyết định APPROVE (khôi phục) hoặc REJECT (từ chối) cho nội dung đang chờ duyệt
    [HttpPost("decision")]
    [Authorize] // Yêu cầu đăng nhập và kiểm tra quyền vận hành bên trong action
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ProcessOperatorDecision([FromBody] OperatorDecisionRequest request, CancellationToken ct)
    {
        if (!IsAuthorizedOperator())
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(request.Decision))
        {
            return BadRequest(new ApiResponse<bool>(false, "Quyết định phải là APPROVE hoặc REJECT.", false));
        }

        var result = await _moderationService.ProcessOperatorDecisionAsync(StaffId, request, ct);
        var message = string.Equals(request.Decision, "APPROVE", StringComparison.OrdinalIgnoreCase)
            ? "Đã phê duyệt và khôi phục nội dung thành công."
            : "Đã từ chối nội dung thành công.";

        return Ok(new ApiResponse<bool>(true, message, result));
    }
}
