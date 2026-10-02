using MediatR;
using Microsoft.AspNetCore.Mvc;
using Governance.Application.DTOs;
using Governance.Application.Features.AuditLogs.Queries.ExportAuditLogs;
using Governance.Application.Features.AuditLogs.Queries.GetAuditLogById;
using Governance.Application.Features.AuditLogs.Queries.GetAuditLogsList;

namespace Governance.API.Controllers;

[ApiController]
[Route("api/system-logs/audit")]
public class AuditLogsController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuditLogsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// View Audit Logs list with pagination and optional filters (Admin only)
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AuditLogDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<AuditLogDto>>> GetList([FromQuery] GetAuditLogsListQuery query, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// View Audit Log detail by Id (Admin only)
    /// </summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(AuditLogDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuditLogDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetAuditLogByIdQuery(id), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Export System Logs to CSV or JSON format (Admin only)
    /// </summary>
    [HttpGet("export")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Export([FromQuery] ExportAuditLogsQuery query, CancellationToken cancellationToken)
    {
        var fileDto = await _mediator.Send(query, cancellationToken);
        return File(fileDto.FileContents, fileDto.ContentType, fileDto.FileName);
    }
}
