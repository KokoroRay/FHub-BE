using MediatR;
using Microsoft.AspNetCore.Mvc;
using Taxonomy.Application.DTOs;
using Taxonomy.Application.Features.Majors.Commands.CreateMajor;
using Taxonomy.Application.Features.Majors.Commands.DeleteMajor;
using Taxonomy.Application.Features.Majors.Commands.UpdateMajor;
using Taxonomy.Application.Features.Majors.Queries.GetMajorById;
using Taxonomy.Application.Features.Majors.Queries.GetMajorsList;

namespace Taxonomy.API.Controllers;

[ApiController]
[Route("api/majors")]
public class MajorsController : ControllerBase
{
    private readonly IMediator _mediator;

    public MajorsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Create a new Major (Admin only)
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(MajorDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MajorDto>> Create([FromBody] CreateMajorCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.MajorId }, result);
    }

    /// <summary>
    /// Update an existing Major (Admin only)
    /// </summary>
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(MajorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MajorDto>> Update(long id, [FromBody] UpdateMajorCommand command, CancellationToken cancellationToken)
    {
        if (id != command.MajorId)
        {
            return BadRequest(new { message = "Path parameter id must match payload MajorId." });
        }

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Delete a Major by Id (Admin only)
    /// </summary>
    [HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteMajorCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// View Major detail by Id
    /// </summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(MajorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MajorDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetMajorByIdQuery(id), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// View Majors list with pagination and optional search filter
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<MajorDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<MajorDto>>> GetList([FromQuery] GetMajorsListQuery query, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }
}
