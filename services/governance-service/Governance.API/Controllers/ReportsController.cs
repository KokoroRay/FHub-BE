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
[Authorize(Policy = "Moderator")]
public sealed class ReportsController(IMediator mediator) : ControllerBase
{
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new GovernanceException("UNAUTHORIZED: A valid subject claim is required.");

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct, [FromQuery] string? status = null,
        [FromQuery] string? targetType = null, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
        => Ok(ApiResponse<ReportPage>.Ok(await mediator.Send(new GetReportsQuery(UserId, status, targetType, pageNumber, pageSize), ct)));

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
        => Ok(ApiResponse<ContentReportDto>.Ok(await mediator.Send(new GetReportQuery(UserId, id), ct)));

    [HttpPost("{id:long}/process")]
    [HttpPut("{id:long}/process")]
    public async Task<IActionResult> Process(long id, [FromBody] ProcessReportRequest request, CancellationToken ct)
    {
        var command = new Governance.Application.Features.Commands.Reports.ProcessContentReportCommand(
            ReportId: id,
            PerformedByStaffId: UserId,
            Status: request.Status,
            ResolutionNote: request.ResolutionNote,
            ActionType: request.ActionType,
            ActionReason: request.ActionReason
        );
        var result = await mediator.Send(command, ct);
        return Ok(ApiResponse<ContentReportDto>.Ok(result, "Content report processed successfully."));
    }
}
