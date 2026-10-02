using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Dashboard;
using Governance.Application.Features.Queries.Dashboard;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Governance.API.Controllers;

/// <summary>
/// Executive Admin Dashboard Aggregator Endpoint.
/// Aggregates cross-domain operational metrics (Users, Tickets, Academic Overview, System Health, Audit Logs)
/// into a single, high-performance payload for the Admin Dashboard UI.
/// </summary>
[ApiController]
[Route("api/dashboard")]
[Route("api/governance/dashboard")]
[Authorize(Roles = "Admin")]
[Produces("application/json")]
public class DashboardController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(IMediator mediator, ILogger<DashboardController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Retrieves executive aggregated dashboard metrics for Admin overview.
    /// Supports timeframe filter ('Today', '7 Days', '30 Days').
    /// </summary>
    [HttpGet]
    [HttpGet("stats")]
    [ProducesResponseType(typeof(ApiResponse<AdminDashboardStatsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetDashboardStats(
        [FromQuery] string? timeframe = "Today",
        CancellationToken cancellationToken = default)
    {
        var query = new GetAdminDashboardStatsQuery(timeframe);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<AdminDashboardStatsDto>.Ok(result, "Dashboard statistics retrieved successfully."));
    }
}
