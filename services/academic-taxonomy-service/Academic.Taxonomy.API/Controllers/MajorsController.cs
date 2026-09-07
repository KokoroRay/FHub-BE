using System.Collections.Generic;
using System.Threading.Tasks;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Features.Majors.Commands.CreateMajor;
using Academic.Taxonomy.Application.Features.Majors.Commands.DeleteMajor;
using Academic.Taxonomy.Application.Features.Majors.Commands.UpdateMajor;
using Academic.Taxonomy.Application.Features.Majors.Queries.GetMajorById;
using Academic.Taxonomy.Application.Features.Majors.Queries.GetMajorsList;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Academic.Taxonomy.API.Controllers;

[ApiController]
[Route("api/admin/majors")]
// [Authorize(Roles = "Admin")] // Kept commented if not globally enabled for dev, but standard practice is here.
public class MajorsController : ControllerBase
{
    private readonly IMediator _mediator;

    public MajorsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    [ProducesResponseType(typeof(MajorDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateMajor([FromBody] CreateMajorDto request)
    {
        var result = await _mediator.Send(new CreateMajorCommand(request));
        return CreatedAtAction(nameof(GetMajorById), new { id = result.MajorId }, result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<MajorDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMajorsList([FromQuery] string? searchTerm)
    {
        var result = await _mediator.Send(new GetMajorsListQuery(searchTerm));
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MajorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMajorById([FromRoute] int id)
    {
        var result = await _mediator.Send(new GetMajorByIdQuery(id));
        return Ok(result);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(MajorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateMajor([FromRoute] int id, [FromBody] UpdateMajorDto request)
    {
        var result = await _mediator.Send(new UpdateMajorCommand(id, request));
        return Ok(result);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteMajor([FromRoute] int id)
    {
        await _mediator.Send(new DeleteMajorCommand(id));
        return NoContent();
    }
}
