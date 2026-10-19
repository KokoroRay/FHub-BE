using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Application.Features.Majors.Commands.AddCourseToSemester;
using Taxonomy.Application.Features.Majors.Commands.CreateMajor;
using Taxonomy.Application.Features.Majors.Commands.DeleteMajor;
using Taxonomy.Application.Features.Majors.Commands.RemoveCourseFromSemester;
using Taxonomy.Application.Features.Majors.Commands.UpdateMajor;
using Taxonomy.Application.Features.Majors.Queries.GetMajorByCode;
using Taxonomy.Application.Features.Majors.Queries.GetMajorById;
using Taxonomy.Application.Features.Majors.Queries.GetMajorsList;

namespace Taxonomy.API.Controllers;

/// <summary>
/// Endpoints for Major Management (Taxonomy service).
/// Mutation endpoints (Create, Update, Delete, AddCourse, RemoveCourse) require the Admin role.
/// Query endpoints (GetList, GetById, GetByCode) are accessible to <c>Admin</c> and <c>Community Moderator</c> roles.
/// </summary>
[ApiController]
[Route("api/majors")]
[Produces("application/json")]
public class MajorsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<MajorsController> _logger;

    public MajorsController(IMediator mediator, ILogger<MajorsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// 1. Create a new Major (Admin only).
    /// </summary>
    /// <param name="request">Major creation payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<MajorDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateMajorRequest request,
        CancellationToken cancellationToken = default)
    {
        var command = new CreateMajorCommand(
            request.MajorCode,
            request.MajorName,
            request.Description,
            request.IsActive
        );

        var result = await _mediator.Send(command, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.MajorId },
            ApiResponse<MajorDto>.Created(result, "Major created successfully."));
    }

    /// <summary>
    /// 2. View Majors List with pagination, search, and active status filter.
    /// Accessible by Admin and Community Moderator roles.
    /// </summary>
    /// <param name="search">Optional search term matching code or name.</param>
    /// <param name="isActive">Optional active status filter.</param>
    /// <param name="pageNumber">1-based page number (default 1).</param>
    /// <param name="pageSize">Page size between 1 and 100 (default 20).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator,Student,Alumni,SchoolRepresentative")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<MajorDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetList(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetMajorsListQuery(
            PageNumber: pageNumber,
            PageSize: pageSize,
            SearchTerm: search,
            IsActive: isActive
        );

        var result = await _mediator.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<MajorDto>>.Ok(result, $"Retrieved {result.TotalCount} major(s)."));
    }

    /// <summary>
    /// 3A. View Major Detail by ID (includes linked campuses, curricula, and 9-semester matrix).
    /// Accessible by Admin and Community Moderator roles.
    /// </summary>
    /// <param name="id">Primary key of the Major.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:long}")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator,Student,Alumni,SchoolRepresentative")]
    [ProducesResponseType(typeof(ApiResponse<MajorDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        long id,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetMajorByIdQuery(id), cancellationToken);
        return Ok(ApiResponse<MajorDetailDto>.Ok(result, "Major details retrieved successfully."));
    }

    /// <summary>
    /// 3B. View Major Detail by Major Code (e.g., 'SE', 'IA') with 9-semester matrix and prerequisites.
    /// Supports direct matching for UI route /majors/:code.
    /// Accessible by Admin and Community Moderator roles.
    /// </summary>
    /// <param name="code">Code of the Major.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("code/{code}")]
    [HttpGet("{code}")]
    [Authorize(Roles = "Admin,CommunityModerator,Moderator,Community Moderator,Student,Alumni,SchoolRepresentative")]
    [ProducesResponseType(typeof(ApiResponse<MajorDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCode(
        string code,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetMajorByCodeQuery(code), cancellationToken);
        return Ok(ApiResponse<MajorDetailDto>.Ok(result, "Major details retrieved successfully."));
    }

    /// <summary>
    /// 4. Update an existing Major (Admin only).
    /// MajorCode is immutable.
    /// </summary>
    /// <param name="id">Primary key of the Major to update.</param>
    /// <param name="request">Update payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPut("{id:long}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<MajorDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateMajorRequest request,
        CancellationToken cancellationToken = default)
    {
        var command = new UpdateMajorCommand(
            id,
            request.MajorName,
            request.Description,
            request.IsActive
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<MajorDto>.Ok(result, "Major updated successfully."));
    }

    /// <summary>
    /// 5. Delete a Major by ID (Admin only).
    /// Verifies referential integrity: deletion is rejected with 409 Conflict if linked to campuses or curricula.
    /// </summary>
    /// <param name="id">Primary key of the Major to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        long id,
        CancellationToken cancellationToken = default)
    {
        await _mediator.Send(new DeleteMajorCommand(id), cancellationToken);
        return Ok(ApiResponse.Ok("Major deleted successfully."));
    }

    /// <summary>
    /// 6. Add or map a course node to a specific semester in this major's curriculum (Admin only).
    /// </summary>
    /// <param name="id">Primary key of the Major.</param>
    /// <param name="request">Course node assignment payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("{id:long}/curriculum-courses")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<MajorDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddCourseToSemester(
        long id,
        [FromBody] AddCourseToSemesterRequest request,
        CancellationToken cancellationToken = default)
    {
        var command = new AddCourseToSemesterCommand(
            MajorId: id,
            SemesterNumber: request.SemesterNumber,
            CourseCode: request.CourseCode,
            CourseTitle: request.CourseTitle,
            Credits: request.Credits,
            Prerequisites: request.Prerequisites,
            IsMandatory: request.IsMandatory
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<MajorDetailDto>.Ok(result, $"Added course '{request.CourseCode}' to Semester {request.SemesterNumber}."));
    }

    /// <summary>
    /// 7. Remove a course node from a semester in this major's curriculum (Admin only).
    /// </summary>
    /// <param name="id">Primary key of the Major.</param>
    /// <param name="courseCode">Course code to remove.</param>
    /// <param name="semester">Semester number.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpDelete("{id:long}/curriculum-courses/{courseCode}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<MajorDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveCourseFromSemester(
        long id,
        string courseCode,
        [FromQuery] short semester = 1,
        CancellationToken cancellationToken = default)
    {
        var command = new RemoveCourseFromSemesterCommand(
            MajorId: id,
            SemesterNumber: semester,
            CourseCode: courseCode
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(ApiResponse<MajorDetailDto>.Ok(result, $"Removed course '{courseCode}' from Semester {semester}."));
    }
}
