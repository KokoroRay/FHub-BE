using System.Security.Claims;
using Content.Application.DTOs.Articles;
using Content.Application.DTOs.Questions;
using Content.Application.Features.Commands.Questions;
using Content.Application.Features.Queries.Questions;
using Content.Application.Interfaces;
using Content.Application.Services;
using Content.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Content.API.Controllers;

// Controller quản lý bình luận cho các câu trả lời trong mục Q&A
[ApiController]
[Route("api/content")]
public sealed class CommentsController(
    IMediator mediator,
    INotificationDispatcher? notificationDispatcher = null,
    IAnswerRepository? answerRepository = null) : ControllerBase
{
    // Lấy UserId bắt buộc từ claim "sub" của JWT Token
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new QuestionException("UNAUTHORIZED", "A valid subject claim is required.");

    // Lấy UserId tùy chọn cho các endpoint cho phép truy cập ẩn danh
    private long? OptionalUserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0 ? id : null;

    // Kiểm tra người dùng hiện tại có quyền quản trị (Admin hoặc CommunityModerator) không
    private bool IsPrivileged => User.IsInRole("Admin") || User.IsInRole("CommunityModerator");

    // Tạo bình luận mới cho một câu trả lời
    [HttpPost("answers/{answerId:long}/comments")]
    [Authorize(Roles = "Student,Alumni,SchoolRepresentative,CommunityModerator,Admin")] // Cho phép người dùng đã đăng nhập có vai trò hợp lệ bình luận
    public async Task<IActionResult> CreateAnswerComment(long answerId, [FromBody] CreateCommentRequest request, CancellationToken ct)
    {
        var command = new CreateCommentCommand(UserId, null, answerId, request);
        var result = await mediator.Send(command, ct);

        long? questionId = null;
        if (answerRepository is not null)
        {
            var answer = await answerRepository.FindAnswerAsync(answerId, ct);
            questionId = answer?.QuestionId;
        }

        var actionUrl = questionId.HasValue ? $"/questions/{questionId.Value}" : $"/answers/{answerId}";
        await MentionParser.DispatchMentionsAsync(
            notificationDispatcher, request.Body, UserId, actionUrl, "ANSWER", answerId, ct);

        if (notificationDispatcher is not null && questionId.HasValue)
        {
            await notificationDispatcher.BroadcastRoomEventAsync(
                $"post:QUESTION:{questionId.Value}",
                "POST_LIVE_UPDATE",
                new { action = "COMMENT_CREATED", questionId = questionId.Value, answerId, commentId = result.CommentId, authorUserId = UserId },
                ct);
        }

        return Created($"/api/content/answers/{answerId}/comments/{result.CommentId}", OkData(result));
    }

    // Lấy danh sách bình luận của một câu trả lời
    [HttpGet("answers/{answerId:long}/comments")]
    public async Task<IActionResult> ListAnswerComments(long answerId, CancellationToken ct)
    {
        var query = new GetCommentsByAnswerQuery(OptionalUserId, answerId, IsPrivileged);
        var result = await mediator.Send(query, ct);
        return Ok(OkData(result));
    }

    // Chỉnh sửa nội dung bình luận (chỉ tác giả hoặc quản trị viên)
    [HttpPut("comments/{id:long}")]
    [Authorize] // Yêu cầu đăng nhập
    public async Task<IActionResult> Update(long id, [FromBody] UpdateCommentRequest request, CancellationToken ct)
    {
        var command = new UpdateCommentCommand(UserId, id, request, IsPrivileged);
        var result = await mediator.Send(command, ct);
        return Ok(OkData(result));
    }

    // Xóa bình luận (chỉ tác giả hoặc quản trị viên)
    [HttpDelete("comments/{id:long}")]
    [Authorize] // Yêu cầu đăng nhập
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await mediator.Send(new DeleteCommentCommand(UserId, id, IsPrivileged), ct);
        return Ok(new ApiResponse<object>(true, "Comment deleted successfully.", null));
    }

    // Đóng gói dữ liệu trả về theo định dạng ApiResponse thành công
    private static ApiResponse<T> OkData<T>(T data) => new(true, "Request completed successfully.", data);
}
