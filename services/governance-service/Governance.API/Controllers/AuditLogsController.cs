using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.AuditLogs;
using Governance.Application.Features.Queries.AuditLogs;

namespace Governance.API.Controllers;

/// <summary>
/// Endpoints for System Log Management / Audit Logs.
/// All operations require the Admin role.
/// </summary>
[ApiController]
[Route("api/audit-logs")]
[Route("api/admin/audit-logs")]
[Route("api/system-logs")]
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

    /// <summary>
    /// View Audit Logs List: Returns a paginated list of audit logs.
    /// Supports multi-field filtering by ActionType, EntityType, ActorAccountId, date range, and keyword search.
    /// </summary>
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

    /// <summary>
    /// View Audit Log Detail: Returns full details of a single audit log by its ID.
    /// </summary>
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

    /// <summary>
    /// Export System Logs: Exports audit logs to a downloadable CSV or JSON file based on filter criteria.
    /// </summary>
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
