using System.Collections.Generic;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Identity.Application.DTOs;
using Identity.Application.Features.UserAccess.Commands;
using Identity.Application.Features.UserAccess.Queries;

namespace Identity.API.Controllers;

[ApiController]
[Route("api/admin/users")]
public class UserAccessController : ControllerBase
{
    private readonly IMediator _mediator;

    public UserAccessController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Gán một Role cho User (Staff, Community Moderator, School Rep, Alumni,...)
    /// </summary>
    [HttpPost("{userId:int}/roles")]
    [ProducesResponseType(typeof(UserRoleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AttachRoleToUser([FromRoute] int userId, [FromBody] AttachRoleToUserRequest request)
    {
        var result = await _mediator.Send(new AttachRoleToUserCommand(userId, request));
        return Ok(result);
    }

    /// <summary>
    /// Gỡ một Role khỏi User
    /// </summary>
    [HttpDelete("{userId:int}/roles/{roleId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DetachRoleFromUser([FromRoute] int userId, [FromRoute] int roleId)
    {
        await _mediator.Send(new DetachRoleFromUserCommand(userId, roleId));
        return NoContent();
    }

    /// <summary>
    /// Lấy danh sách Roles được gán cho User
    /// </summary>
    [HttpGet("{userId:int}/roles")]
    [ProducesResponseType(typeof(List<RoleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserRoles([FromRoute] int userId)
    {
        var result = await _mediator.Send(new GetUserRolesQuery(userId));
        return Ok(result);
    }

    /// <summary>
    /// Gán trực tiếp một Policy lẻ (Inline Policy) cho User đặc cách
    /// </summary>
    [HttpPost("{userId:int}/inline-policies")]
    [ProducesResponseType(typeof(UserPolicyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AttachInlinePolicyToUser([FromRoute] int userId, [FromBody] AttachInlinePolicyToUserRequest request)
    {
        var result = await _mediator.Send(new AttachInlinePolicyToUserCommand(userId, request));
        return Ok(result);
    }

    /// <summary>
    /// Gỡ một Inline Policy khỏi User
    /// </summary>
    [HttpDelete("{userId:int}/inline-policies/{policyId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DetachInlinePolicyFromUser([FromRoute] int userId, [FromRoute] int policyId)
    {
        await _mediator.Send(new DetachInlinePolicyFromUserCommand(userId, policyId));
        return NoContent();
    }

    /// <summary>
    /// Lấy danh sách Inline Policies được gán trực tiếp cho User
    /// </summary>
    [HttpGet("{userId:int}/inline-policies")]
    [ProducesResponseType(typeof(List<PolicyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserInlinePolicies([FromRoute] int userId)
    {
        var result = await _mediator.Send(new GetUserInlinePoliciesQuery(userId));
        return Ok(result);
    }

    /// <summary>
    /// Lấy toàn bộ quyền hạn thực tế (Effective Permissions) của User (tổng hợp từ Roles + Inline Policies)
    /// </summary>
    [HttpGet("{userId:int}/permissions")]
    [ProducesResponseType(typeof(UserEffectivePermissionsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserEffectivePermissions([FromRoute] int userId)
    {
        var result = await _mediator.Send(new GetUserEffectivePermissionsQuery(userId));
        return Ok(result);
    }
}
