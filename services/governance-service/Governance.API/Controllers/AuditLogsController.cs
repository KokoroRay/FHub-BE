using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.AuditLogs;
using Governance.Application.Features.Queries.AuditLogs;

namespace Governance.API.Controllers;

// Controller quản lý nhật ký hệ thống (Audit Logs)
[ApiController]
[Route("api/audit-logs")]
[Route("api/admin/audit-logs")]
[Route("api/system-logs")]
// Chỉ cho phép Admin truy cập toàn bộ endpoint nhật ký kiểm toán
[Authorize(Roles = "Admin")]
public sealed class AuditLogsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<AuditLogsController> _logger;

    public AuditLogsController(IMediator mediator, ILogger<AuditLogsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    // Lấy danh sách nhật ký kiểm toán có phân trang và lọc đa điều kiện (loại hành động, thực thể, người thực hiện, thời gian, từ khóa)
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AuditLogDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetList(
        [FromQuery] string? actionType,
        [FromQuery] string? entityType,
        [FromQuery] long? actorAccountId,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] string? searchTerm,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetAuditLogsListQuery(actionType, entityType, actorAccountId, fromUtc, toUtc, searchTerm, pageNumber, pageSize),
            cancellationToken);

        return Ok(ApiResponse<PagedResult<AuditLogDto>>.Ok(result,
            $"Retrieved {result.TotalCount} audit log(s)."));
    }

    // Xem chi tiết một bản ghi nhật ký kiểm toán theo ID
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<AuditLogDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetById(
        long id,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetAuditLogDetailQuery(id), cancellationToken);
        return Ok(ApiResponse<AuditLogDetailDto>.Ok(result, "Audit log retrieved successfully."));
    }

    // Xuất nhật ký hệ thống ra file CSV hoặc JSON theo bộ lọc để tải xuống
    [HttpGet("export")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Export(
        [FromQuery] string format = "csv",
        [FromQuery] string? actionType = null,
        [FromQuery] string? entityType = null,
        [FromQuery] long? actorAccountId = null,
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        [FromQuery] int maxRecords = 1000,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new ExportSystemLogsQuery(format, actionType, entityType, actorAccountId, fromUtc, toUtc, maxRecords),
            cancellationToken);

        return File(result.FileBytes, result.ContentType, result.FileName);
    }
}
