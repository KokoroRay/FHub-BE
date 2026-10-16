using System.Security.Claims;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.CourseReviews;
using Content.Application.Features.Commands.CourseReviews;
using Content.Application.Features.Queries.CourseReviews;
using Content.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

[ApiController]
[Route("api/content/course-reviews")]
public sealed class CourseReviewsController(IMediator mediator) : ControllerBase
{
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new CourseReviewException("UNAUTHORIZED", "A valid subject claim is required.");

    private long? OptionalUserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0 ? id : null;

    private bool IsPrivileged => User.IsInRole("Admin") || User.IsInRole("CommunityModerator");

    [HttpPost]
    [Authorize(Roles = "Student,Alumni,SchoolRepresentative,CommunityModerator,Admin")]
    public async Task<IActionResult> Create([FromBody] CreateCourseReviewRequest request, CancellationToken ct)
    {
        var command = new CreateCourseReviewCommand(UserId, request);
        var result = await mediator.Send(command, ct);
        return CreatedAtAction(nameof(Get), new { id = result.CourseReviewId }, OkData(result));
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> List(
        [FromQuery] long? courseId = null,
        [FromQuery] string? semesterCode = null,
        [FromQuery] short? academicYear = null,
        [FromQuery] short? minRating = null,
        [FromQuery] short? maxRating = null,
        [FromQuery] long? semanticTagId = null,
        [FromQuery] bool mine = false,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = new GetCourseReviewsListQuery(
            OptionalUserId,
            courseId,
            semesterCode,
            academicYear,
            minRating,
            maxRating,
            semanticTagId,
            mine,
            search,
            sortBy,
            pageNumber,
            pageSize);

        var page = await mediator.Send(query, ct);
        return Ok(OkData(page));
    }

    [HttpGet("{id:long}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetCourseReviewDetailQuery(OptionalUserId, id, IsPrivileged), ct);
        return Ok(OkData(result));
    }

    [HttpPut("{id:long}")]
    [Authorize]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateCourseReviewRequest request, CancellationToken ct)
    {
        var command = new UpdateCourseReviewCommand(UserId, id, request, IsPrivileged);
        var result = await mediator.Send(command, ct);
        return Ok(OkData(result));
    }

    [HttpDelete("{id:long}")]
    [Authorize]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await mediator.Send(new DeleteCourseReviewCommand(UserId, id, IsPrivileged), ct);
        return Ok(new ApiResponse<object>(true, "Course review deleted successfully.", null));
    }

    private static ApiResponse<T> OkData<T>(T data) => new(true, "Request completed successfully.", data);
}
