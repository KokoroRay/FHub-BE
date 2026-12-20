using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taxonomy.Application.DTOs.Campuses;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.Features.Campuses.Commands.CreateCampus;
using Taxonomy.Application.Features.Campuses.Commands.DeleteCampus;
using Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;
using Taxonomy.Application.Features.Campuses.Queries.GetCampusById;
using Taxonomy.Application.Features.Campuses.Queries.GetCampusList;

namespace Taxonomy.API.Controllers;

// Controller quản lý danh mục cơ sở đào tạo (Campus)
[ApiController]
[Route("api/campuses")]
public class CampusesController : ControllerBase
{
    private readonly IMediator _mediator;

    public CampusesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // Tạo mới một cơ sở đào tạo
    [HttpPost]
    [Authorize(Roles = "Admin")] // Chỉ Admin mới có quyền tạo cơ sở đào tạo
    [ProducesResponseType(typeof(CampusDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CampusDto>> Create([FromBody] CreateCampusCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.CampusId }, result);
    }

    // Cập nhật thông tin cơ sở đào tạo theo Id
    [HttpPut("{id:long}")]
    [Authorize(Roles = "Admin")] // Chỉ Admin mới có quyền cập nhật cơ sở đào tạo
    [ProducesResponseType(typeof(CampusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CampusDto>> Update(long id, [FromBody] UpdateCampusCommand command, CancellationToken cancellationToken)
    {
        if (id != command.CampusId)
        {
            return BadRequest(new { message = "Path parameter id must match payload CampusId." });
        }

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    // Xóa cơ sở đào tạo theo Id
    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Admin")] // Chỉ Admin mới có quyền xóa cơ sở đào tạo
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteCampusCommand(id), cancellationToken);
        return NoContent();
    }

    // Xem chi tiết cơ sở đào tạo theo Id
    [HttpGet("{id:long}")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Student,Alumni,SchoolRepresentative")] // Cho phép người dùng đã đăng nhập có vai trò hợp lệ tra cứu
    [ProducesResponseType(typeof(CampusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CampusDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetCampusByIdQuery(id), cancellationToken);
        return Ok(result);
    }

    // Lấy danh sách cơ sở đào tạo có phân trang và lọc tìm kiếm
    [HttpGet]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Student,Alumni,SchoolRepresentative")] // Cho phép người dùng đã đăng nhập có vai trò hợp lệ tra cứu
    [ProducesResponseType(typeof(PagedResult<CampusDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<CampusDto>>> GetList([FromQuery] GetCampusListQuery query, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }
}
