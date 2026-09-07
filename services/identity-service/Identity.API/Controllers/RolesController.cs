using System.Collections.Generic;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Identity.Application.DTOs;
using Identity.Application.Features.Roles.Commands;
using Identity.Application.Features.Roles.Queries;
using Identity.Application.Features.RolePolicies.Commands;
using Identity.Application.Features.RolePolicies.Queries;

namespace Identity.API.Controllers;

[ApiController]
[Route("api/admin/roles")]
public class RolesController : ControllerBase
{
    private readonly IMediator _mediator;

    public RolesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Tạo mới một Role (có thể kèm danh sách Policy IDs ban đầu)
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RoleDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateRole([FromBody] CreateRoleRequest request)
    {
        var result = await _mediator.Send(new CreateRoleCommand(request));
        return CreatedAtAction(nameof(GetRoleById), new { id = result.RoleId }, result);
    }

    /// <summary>
    /// Lấy danh sách Roles (hỗ trợ phân trang và tìm kiếm)
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<RoleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRoles([FromQuery] RoleFilterQuery query)
    {
        var result = await _mediator.Send(new GetRolesQuery(query));
        return Ok(result);
    }

    /// <summary>
    /// Lấy thông tin chi tiết một Role kèm danh sách các Policy thuộc Role
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RoleDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRoleById([FromRoute] int id)
    {
        var result = await _mediator.Send(new GetRoleByIdQuery(id));
        return Ok(result);
    }

    /// <summary>
    /// Cập nhật thông tin Role (bảo vệ system role khỏi đổi tên vi phạm)
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(RoleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateRole([FromRoute] int id, [FromBody] UpdateRoleRequest request)
    {
        var result = await _mediator.Send(new UpdateRoleCommand(id, request));
        return Ok(result);
    }

    /// <summary>
    /// Xóa một Role (chặn xóa system role và role đang có active user)
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteRole([FromRoute] int id)
    {
        await _mediator.Send(new DeleteRoleCommand(id));
        return NoContent();
    }

    /// <summary>
    /// Gán một Policy vào Role
    /// </summary>
    [HttpPost("{roleId:int}/policies")]
    [ProducesResponseType(typeof(RolePolicyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AttachPolicyToRole([FromRoute] int roleId, [FromBody] AttachPolicyToRoleRequest request)
    {
        var result = await _mediator.Send(new AttachPolicyToRoleCommand(roleId, request));
        return Ok(result);
    }

    /// <summary>
    /// Gỡ một Policy khỏi Role
    /// </summary>
    [HttpDelete("{roleId:int}/policies/{policyId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DetachPolicyFromRole([FromRoute] int roleId, [FromRoute] int policyId)
    {
        await _mediator.Send(new DetachPolicyFromRoleCommand(roleId, policyId));
        return NoContent();
    }

    /// <summary>
    /// Lấy danh sách Policies được gán vào Role
    /// </summary>
    [HttpGet("{roleId:int}/policies")]
    [ProducesResponseType(typeof(List<PolicyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRolePolicies([FromRoute] int roleId)
    {
        var result = await _mediator.Send(new GetRolePoliciesQuery(roleId));
        return Ok(result);
    }
}
