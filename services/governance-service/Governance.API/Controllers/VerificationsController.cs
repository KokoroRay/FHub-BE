using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Governance.Application.DTOs;
using Governance.Application.DTOs.Verifications;
using Governance.Application.Features.Verifications.Commands;
using Governance.Application.Features.Verifications.Queries;

namespace Governance.API.Controllers;

[ApiController]
[Route("api/staff/verifications")]
public class VerificationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public VerificationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// 4. View Verification Requests List (Xem danh sách đơn xác thực tài khoản thủ công)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<VerificationRequestDto>>> GetVerifications(
        [FromQuery] VerificationFilterQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetVerificationRequestsQuery(query), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// 4.1. View Verification Request Detail (Xem chi tiết hồ sơ xác thực và chứng từ)
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<VerificationRequestDto>> GetVerificationById(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetVerificationRequestByIdQuery(id), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// 4.2. Process Manual Account Verification (Duyệt hoặc Từ chối hồ sơ xác thực)
    /// </summary>
    [HttpPost("{id}/process")]
    public async Task<ActionResult<VerificationRequestDto>> ProcessVerification(
        [FromRoute] int id,
        [FromBody] ProcessVerificationRequest request,
        [FromHeader(Name = "X-Staff-Id")] int? headerStaffId,
        CancellationToken cancellationToken)
    {
        int staffId = headerStaffId ?? 2;
        var result = await _mediator.Send(new ProcessVerificationRequestCommand(id, staffId, request), cancellationToken);
        return Ok(result);
    }
}
