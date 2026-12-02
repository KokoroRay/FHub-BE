using System.Security.Claims;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Reports;
using Governance.Application.Features.Queries.Reports;
using Governance.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Governance.API.Controllers;

/*
 * LUỒNG DỮ LIỆU REPORTS CONTROLLER - CONTENT REPORT (TỪ TRÊN XUỐNG DƯỚI):
 * 1. Nhận HTTP request từ Client/Ingress (`/api/governance/reports`) sau khi qua Exception/Auth middleware (`[Authorize]`).
 * 2. Lấy `UserId` từ JWT claim `sub`, đóng gói `CreateContentReportCommand` (hoặc Query danh sách/chi tiết) gửi qua `mediator.Send(...)`.
 * 3. Handler kiểm tra hợp lệ & chống spam báo cáo -> gọi Repository lưu `ContentReport` vào PostgreSQL (schema `"Governance"`).
 * 4. Trả `ApiResponse<T>` (kèm kết quả tạo report hoặc danh sách hàng đợi kiểm duyệt) về lại Client.
 */

// Controller quản lý báo cáo vi phạm nội dung từ người dùng và hàng đợi xử lý của kiểm duyệt viên
[ApiController]
[Route("api/governance/reports")]
// Yêu cầu người dùng đã đăng nhập cho tất cả endpoint báo cáo
[Authorize]
public sealed class ReportsController(IMediator mediator) : ControllerBase
{
    // Lấy UserId từ claim "sub" của JWT token
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new GovernanceException("UNAUTHORIZED: A valid subject claim is required.");

    // Người dùng gửi báo cáo vi phạm nội dung vào hàng đợi kiểm duyệt
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateContentReportRequest request, CancellationToken ct)
    {
        var command = new Governance.Application.Features.Commands.Reports.CreateContentReportCommand(
            ReporterUserId: UserId,
            TargetType: request.TargetType,
            TargetId: request.TargetId,
            ReasonCode: request.ReasonCode,
            Description: request.Description,
            EvidenceUrl: request.EvidenceUrl
        );
        var result = await mediator.Send(command, ct);
        return StatusCode(201, ApiResponse<ContentReportDto>.Ok(result, "Content report submitted to moderation queue."));
    }

    // Lấy danh sách báo cáo vi phạm có phân trang và lọc theo trạng thái, loại nội dung, mã lý do
    [HttpGet]
    // Chỉ cho phép Moderator/Admin xem hàng đợi báo cáo
    [Authorize(Policy = "Moderator")]
    public async Task<IActionResult> List(
        CancellationToken ct,
        [FromQuery] string? status = null,
        [FromQuery] string? targetType = null,
        [FromQuery] string? reasonCode = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await mediator.Send(new GetReportsQuery(UserId, status, targetType, reasonCode, pageNumber, pageSize), ct);
        return Ok(ApiResponse<PagedResult<ContentReportDto>>.Ok(result, $"Retrieved {result.TotalCount} report(s)."));
    }

    // Xem chi tiết một báo cáo vi phạm theo ID
    [HttpGet("{id:long}")]
    [Authorize(Policy = "Moderator")]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetReportQuery(UserId, id), ct);
        return Ok(ApiResponse<ContentReportDetailDto>.Ok(result, "Content report retrieved successfully."));
    }

    // Xử lý báo cáo vi phạm (chấp nhận/từ chối và áp dụng biện pháp kỷ luật nếu cần)
    [HttpPost("{id:long}/process")]
    [HttpPut("{id:long}/process")]
    [Authorize(Policy = "Moderator")]
    public async Task<IActionResult> Process(long id, [FromBody] ProcessReportRequest request, CancellationToken ct)
    {
        // Thu thập địa chỉ IP và User-Agent của người xử lý để lưu vào nhật ký kiểm toán
        var ipAddress = HttpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault()
            ?? HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = HttpContext.Request.Headers.UserAgent.ToString();

        var command = new Governance.Application.Features.Commands.Reports.ProcessContentReportCommand(
            ReportId: id,
            PerformedByStaffId: UserId,
            Status: request.Status,
            ResolutionNote: request.ResolutionNote,
            ActionType: request.ActionType,
            ActionReason: request.ActionReason,
            ActionExpiresAt: request.ActionExpiresAt,
            IpAddress: ipAddress,
            UserAgent: userAgent
        );
        var result = await mediator.Send(command, ct);
        return Ok(ApiResponse<ContentReportDto>.Ok(result, "Content report processed successfully."));
    }
}
