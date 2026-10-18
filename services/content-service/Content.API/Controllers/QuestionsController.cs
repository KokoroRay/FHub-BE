using System.Security.Claims;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.Questions;
using Content.Application.Features.Commands.Questions;
using Content.Application.Features.Queries.Questions;
using Content.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

[ApiController]
[Route("api/content/questions")]
public sealed class QuestionsController(IMediator mediator) : ControllerBase
{
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new QuestionException("UNAUTHORIZED", "A valid subject claim is required.");

    private long? OptionalUserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0 ? id : null;

    private bool IsPrivileged => User.IsInRole("Admin") || User.IsInRole("CommunityModerator");

    // ==========================================
    // QUESTION POSTS
    // ==========================================

    [HttpPost]
    [Authorize(Roles = "Student,Alumni,SchoolRepresentative,CommunityModerator,Admin")]
    public async Task<IActionResult> Create([FromBody] CreateQuestionRequest request, CancellationToken ct)
    {
        var command = new CreateQuestionCommand(UserId, request);
        var result = await mediator.Send(command, ct);
        return CreatedAtAction(nameof(Get), new { id = result.QuestionId }, OkData(result));
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> List(
        [FromQuery] long? courseId = null,
        [FromQuery] string? status = null,
        [FromQuery] long? semanticTagId = null,
        [FromQuery] bool mine = false,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = new GetQuestionsListQuery(
            OptionalUserId,
            courseId,
            status,
            semanticTagId,
            mine,
            search,
            sortBy,
            pageNumber,
            pageSize,
            IsPrivileged);

        var page = await mediator.Send(query, ct);
        return Ok(OkData(page));
    }

    [HttpGet("{id:long}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetQuestionDetailQuery(OptionalUserId, id, IsPrivileged), ct);
        return Ok(OkData(result));
    }

    [HttpPut("{id:long}")]
    [Authorize]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateQuestionRequest request, CancellationToken ct)
    {
        var command = new UpdateQuestionCommand(UserId, id, request, IsPrivileged);
        var result = await mediator.Send(command, ct);
        return Ok(OkData(result));
    }

    [HttpDelete("{id:long}")]
    [Authorize]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await mediator.Send(new DeleteQuestionCommand(UserId, id, IsPrivileged), ct);
        return Ok(new ApiResponse<object>(true, "Question post deleted successfully.", null));
    }

    // ==========================================
    // ANSWERS
    // ==========================================

    [HttpPost("{id:long}/answers")]
    [Authorize(Roles = "Student,Alumni,SchoolRepresentative,CommunityModerator,Admin")]
    public async Task<IActionResult> CreateAnswer(long id, [FromBody] CreateAnswerRequest request, CancellationToken ct)
    {
        var command = new CreateAnswerCommand(UserId, id, request);
        var result = await mediator.Send(command, ct);
        return Created($"/api/content/questions/{id}/answers/{result.AnswerId}", OkData(result));
    }

    [HttpGet("{id:long}/answers")]
    [AllowAnonymous]
    public async Task<IActionResult> ListAnswers(long id, CancellationToken ct)
    {
        var query = new GetAnswersByQuestionQuery(OptionalUserId, id, IsPrivileged);
        var result = await mediator.Send(query, ct);
        return Ok(OkData(result));
    }

    [HttpPut("{id:long}/answers/{answerId:long}")]
    [Authorize]
    public async Task<IActionResult> UpdateAnswer(long id, long answerId, [FromBody] UpdateAnswerRequest request, CancellationToken ct)
    {
        var command = new UpdateAnswerCommand(UserId, id, answerId, request, IsPrivileged);
        var result = await mediator.Send(command, ct);
        return Ok(OkData(result));
    }

    [HttpDelete("{id:long}/answers/{answerId:long}")]
    [Authorize]
    public async Task<IActionResult> DeleteAnswer(long id, long answerId, CancellationToken ct)
    {
        await mediator.Send(new DeleteAnswerCommand(UserId, id, answerId, IsPrivileged), ct);
        return Ok(new ApiResponse<object>(true, "Answer deleted successfully.", null));
    }

    // ==========================================
    // BEST ANSWER
    // ==========================================

    [HttpPut("{id:long}/best-answer/{answerId:long}")]
    [Authorize]
    public async Task<IActionResult> MarkBestAnswer(long id, long answerId, CancellationToken ct)
    {
        var command = new MarkBestAnswerCommand(UserId, id, answerId, IsPrivileged);
        var result = await mediator.Send(command, ct);
        return Ok(OkData(result));
    }

    [HttpDelete("{id:long}/best-answer")]
    [Authorize]
    public async Task<IActionResult> UnmarkBestAnswer(long id, CancellationToken ct)
    {
        var command = new UnmarkBestAnswerCommand(UserId, id, IsPrivileged);
        var result = await mediator.Send(command, ct);
        return Ok(OkData(result));
    }

    // ==========================================
    // QUESTION COMMENTS
    // ==========================================

    [HttpPost("{id:long}/comments")]
    [Authorize(Roles = "Student,Alumni,SchoolRepresentative,CommunityModerator,Admin")]
    public async Task<IActionResult> CreateComment(long id, [FromBody] CreateCommentRequest request, CancellationToken ct)
    {
        var command = new CreateCommentCommand(UserId, id, null, request);
        var result = await mediator.Send(command, ct);
        return Created($"/api/content/questions/{id}/comments/{result.CommentId}", OkData(result));
    }

    [HttpGet("{id:long}/comments")]
    [AllowAnonymous]
    public async Task<IActionResult> ListComments(long id, CancellationToken ct)
    {
        var query = new GetCommentsByQuestionQuery(OptionalUserId, id, IsPrivileged);
        var result = await mediator.Send(query, ct);
        return Ok(OkData(result));
    }

    private static ApiResponse<T> OkData<T>(T data) => new(true, "Request completed successfully.", data);
}
