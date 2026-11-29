using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Dashboard;
using Governance.Application.Features.Queries.Dashboard;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Governance.API.Controllers;

// Controller tổng hợp số liệu thống kê cho màn hình Admin Dashboard
[ApiController]
[Route("api/dashboard")]
[Route("api/governance/dashboard")]
// Chỉ cho phép Admin xem thống kê tổng quan hệ thống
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

    // Lấy dữ liệu thống kê tổng hợp theo khoảng thời gian ('Today', '7 Days', '30 Days')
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
