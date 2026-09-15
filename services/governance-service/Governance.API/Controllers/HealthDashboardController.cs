using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Governance.Application.DTOs.Health;
using Governance.Application.Features.Health.Queries;

namespace Governance.API.Controllers;

[ApiController]
[Route("api/staff/health-dashboard")]
public class HealthDashboardController : ControllerBase
{
    private readonly IMediator _mediator;

    public HealthDashboardController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// 7. View System Health Dashboard (Bảng theo dõi sức khỏe hệ thống & chỉ số vận hành)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<SystemHealthDashboardDto>> GetHealthDashboard(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetSystemHealthDashboardQuery(), cancellationToken);
        return Ok(result);
    }
}
