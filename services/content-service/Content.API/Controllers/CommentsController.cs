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
[Route("api/content")]
public sealed class CommentsController(IMediator mediator) : ControllerBase
{
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new QuestionException("UNAUTHORIZED", "A valid subject claim is required.");

    private long? OptionalUserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0 ? id : null;

    private bool IsPrivileged => User.IsInRole("Admin") || User.IsInRole("CommunityModerator");

    [HttpPost("answers/{answerId:long}/comments")]
    [Authorize(Roles = "Student,Alumni,SchoolRepresentative,CommunityModerator,Admin")]
    public async Task<IActionResult> CreateAnswerComment(long answerId, [FromBody] CreateCommentRequest request, CancellationToken ct)
    {
        var command = new CreateCommentCommand(UserId, null, answerId, request);
        var result = await mediator.Send(command, ct);
        return Created($"/api/content/answers/{answerId}/comments/{result.CommentId}", OkData(result));
    }

    [HttpGet("answers/{answerId:long}/comments")]
    [AllowAnonymous]
    public async Task<IActionResult> ListAnswerComments(long answerId, CancellationToken ct)
    {
        var query = new GetCommentsByAnswerQuery(OptionalUserId, answerId, IsPrivileged);
        var result = await mediator.Send(query, ct);
        return Ok(OkData(result));
    }

    [HttpPut("comments/{id:long}")]
    [Authorize]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateCommentRequest request, CancellationToken ct)
    {
        var command = new UpdateCommentCommand(UserId, id, request, IsPrivileged);
        var result = await mediator.Send(command, ct);
        return Ok(OkData(result));
    }

    [HttpDelete("comments/{id:long}")]
    [Authorize]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await mediator.Send(new DeleteCommentCommand(UserId, id, IsPrivileged), ct);
        return Ok(new ApiResponse<object>(true, "Comment deleted successfully.", null));
    }

    private static ApiResponse<T> OkData<T>(T data) => new(true, "Request completed successfully.", data);
}
