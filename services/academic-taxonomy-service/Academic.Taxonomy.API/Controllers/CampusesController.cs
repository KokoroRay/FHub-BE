using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Features.Campuses.Commands.CreateCampus;
using Academic.Taxonomy.Application.Features.Campuses.Commands.DeleteCampus;
using Academic.Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;
using Academic.Taxonomy.Application.Features.Campuses.Queries.GetCampusById;
using Academic.Taxonomy.Application.Features.Campuses.Queries.GetCampusesList;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Academic.Taxonomy.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class CampusesController : ControllerBase
{
    private readonly IMediator _mediator;

    public CampusesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Creates a new Campus.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(CampusDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CampusDto>> Create([FromBody] CreateCampusDto dto, CancellationToken cancellationToken)
    {
        var command = new CreateCampusCommand(dto.CampusCode, dto.CampusName, dto.Address);
        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.CampusId }, result);
    }

    /// <summary>
    /// Retrieves a list of all Campuses, optionally filtered by search term.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<CampusDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CampusDto>>> GetAll([FromQuery] string? searchTerm, CancellationToken cancellationToken)
    {
        var query = new GetCampusesListQuery(searchTerm);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Retrieves details of a specific Campus by ID.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CampusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CampusDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var query = new GetCampusByIdQuery(id);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Updates an existing Campus by ID.
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(CampusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CampusDto>> Update(int id, [FromBody] UpdateCampusDto dto, CancellationToken cancellationToken)
    {
        var command = new UpdateCampusCommand(id, dto.CampusCode, dto.CampusName, dto.Address, dto.IsActive);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Deletes a Campus by ID.
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var command = new DeleteCampusCommand(id);
        await _mediator.Send(command, cancellationToken);
        return NoContent();
    }
}
