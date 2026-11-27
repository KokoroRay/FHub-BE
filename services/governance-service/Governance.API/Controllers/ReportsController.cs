using System.Security.Claims;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Reports;
using Governance.Application.Features.Queries.Reports;
using Governance.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Governance.API.Controllers;

[ApiController]
[Route("api/governance/reports")]
[Authorize]
public sealed class ReportsController(IMediator mediator) : ControllerBase
{
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new GovernanceException("UNAUTHORIZED: A valid subject claim is required.");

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

    [HttpGet]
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

    [HttpGet("{id:long}")]
    [Authorize(Policy = "Moderator")]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetReportQuery(UserId, id), ct);
        return Ok(ApiResponse<ContentReportDetailDto>.Ok(result, "Content report retrieved successfully."));
    }

    [HttpPost("{id:long}/process")]
    [HttpPut("{id:long}/process")]
    [Authorize(Policy = "Moderator")]
    public async Task<IActionResult> Process(long id, [FromBody] ProcessReportRequest request, CancellationToken ct)
    {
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
