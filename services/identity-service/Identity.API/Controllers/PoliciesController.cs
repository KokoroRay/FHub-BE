using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Identity.Application.DTOs;
using Identity.Application.Features.Policies.Commands;
using Identity.Application.Features.Policies.Queries;

namespace Identity.API.Controllers;

[ApiController]
[Route("api/admin/policies")]
public class PoliciesController : ControllerBase
{
    private readonly IMediator _mediator;

    public PoliciesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Tạo mới một chính sách quyền hạn atomic
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(PolicyDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreatePolicy([FromBody] CreatePolicyRequest request)
    {
        var result = await _mediator.Send(new CreatePolicyCommand(request));
        return CreatedAtAction(nameof(GetPolicyById), new { id = result.PolicyId }, result);
    }

    /// <summary>
    /// Lấy danh sách chính sách quyền hạn (hỗ trợ phân trang và tìm kiếm)
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<PolicyDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPolicies([FromQuery] PolicyFilterQuery query)
    {
        var result = await _mediator.Send(new GetPoliciesQuery(query));
        return Ok(result);
    }

    /// <summary>
    /// Lấy thông tin chi tiết một chính sách theo ID
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PolicyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPolicyById([FromRoute] int id)
    {
        var result = await _mediator.Send(new GetPolicyByIdQuery(id));
        return Ok(result);
    }

    /// <summary>
    /// Xóa một chính sách (kiểm tra không bị ràng buộc với role/user nào)
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeletePolicy([FromRoute] int id)
    {
        await _mediator.Send(new DeletePolicyCommand(id));
        return NoContent();
    }
}
