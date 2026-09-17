using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Governance.Application.DTOs;
using Governance.Application.DTOs.SystemAlerts;
using Governance.Application.Features.SystemAlerts.Commands;
using Governance.Application.Features.SystemAlerts.Queries;

namespace Governance.API.Controllers;

[ApiController]
[Route("api/staff/system-alerts")]
public class SystemAlertsController : ControllerBase
{
    private readonly IMediator _mediator;

    public SystemAlertsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// 6. Send System-Wide Alert (Phát thông báo khẩn cấp / bảo trì toàn hệ thống)
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<SystemAlertDto>> CreateAlert(
        [FromBody] CreateSystemAlertRequest request,
        [FromHeader(Name = "X-Staff-Id")] int? headerStaffId,
        CancellationToken cancellationToken)
    {
        int staffId = headerStaffId ?? 2;
        var result = await _mediator.Send(new CreateSystemAlertCommand(staffId, request), cancellationToken);
        return CreatedAtAction(nameof(GetAlerts), new { }, result);
    }

    /// <summary>
    /// 6.1. View All System Alerts (Xem danh sách thông báo hệ thống)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<SystemAlertDto>>> GetAlerts(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetSystemAlertsQuery(pageNumber, pageSize), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// 6.2. View Active System Alerts (Lấy các thông báo đang có hiệu lực để hiển thị banner)
    /// </summary>
    [HttpGet("active")]
    public async Task<ActionResult<List<SystemAlertDto>>> GetActiveAlerts(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetActiveSystemAlertsQuery(), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// 6.3. Deactivate System Alert (Tắt / Hủy thông báo khẩn cấp)
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<ActionResult> DeactivateAlert(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeactivateSystemAlertCommand(id), cancellationToken);
        return NoContent();
    }
}
