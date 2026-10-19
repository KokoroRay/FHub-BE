using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taxonomy.Application.DTOs;
using Taxonomy.Application.Features.Campuses.Commands.CreateCampus;
using Taxonomy.Application.Features.Campuses.Commands.DeleteCampus;
using Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;
using Taxonomy.Application.Features.Campuses.Queries.GetCampusById;
using Taxonomy.Application.Features.Campuses.Queries.GetCampusList;

namespace Taxonomy.API.Controllers;

[ApiController]
[Route("api/campuses")]
public class CampusesController : ControllerBase
{
    private readonly IMediator _mediator;

    public CampusesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Create a new Campus (Admin only)
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(CampusDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CampusDto>> Create([FromBody] CreateCampusCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.CampusId }, result);
    }

    /// <summary>
    /// Update an existing Campus (Admin only)
    /// </summary>
    [HttpPut("{id:long}")]
    [Authorize(Roles = "Admin")]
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

    /// <summary>
    /// Delete a Campus by Id (Admin only)
    /// </summary>
    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteCampusCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// View Campus detail by Id (Accessible by Community Moderator and Admin)
    /// </summary>
    [HttpGet("{id:long}")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Student,Alumni,SchoolRepresentative")]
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

    /// <summary>
    /// View Campus list with pagination and optional search filter (Accessible by Community Moderator and Admin)
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Student,Alumni,SchoolRepresentative")]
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
