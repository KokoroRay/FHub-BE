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

// Controller quản lý câu hỏi (Q&A), câu trả lời, đánh dấu câu trả lời hay nhất và bình luận câu hỏi
[ApiController]
[Route("api/content/questions")]
public sealed class QuestionsController(
    IMediator mediator,
    INotificationDispatcher? notificationDispatcher = null) : ControllerBase
{
    // Lấy UserId bắt buộc từ claim "sub" của JWT Token
    private long UserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0
        ? id : throw new QuestionException("UNAUTHORIZED", "A valid subject claim is required.");

    // Lấy UserId tùy chọn cho các endpoint công khai
    private long? OptionalUserId => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0 ? id : null;

    // Kiểm tra người dùng có quyền quản trị (Admin hoặc CommunityModerator) không
    private bool IsPrivileged => User.IsInRole("Admin") || User.IsInRole("CommunityModerator");

    // --- Bài đăng câu hỏi (Question) ---

    // Tạo một câu hỏi mới
    [HttpPost]
    [Authorize(Roles = "Student,Alumni,SchoolRepresentative,CommunityModerator,Admin")] // Cho phép người dùng đã đăng nhập có vai trò hợp lệ đặt câu hỏi
    public async Task<IActionResult> Create([FromBody] CreateQuestionRequest request, CancellationToken ct)
    {
        var command = new CreateQuestionCommand(UserId, request);
        var result = await mediator.Send(command, ct);
        return CreatedAtAction(nameof(Get), new { id = result.QuestionId }, OkData(result));
    }

    // Lấy danh sách câu hỏi có phân trang và lọc theo môn học, trạng thái, tag, tìm kiếm
    [HttpGet]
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

    // Xem chi tiết một câu hỏi theo ID
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetQuestionDetailQuery(OptionalUserId, id, IsPrivileged), ct);
        return Ok(OkData(result));
    }

    // Cập nhật nội dung câu hỏi (chỉ tác giả hoặc quản trị viên)
    [HttpPut("{id:long}")]
    [Authorize] // Yêu cầu đăng nhập
    public async Task<IActionResult> Update(long id, [FromBody] UpdateQuestionRequest request, CancellationToken ct)
    {
        var command = new UpdateQuestionCommand(UserId, id, request, IsPrivileged);
        var result = await mediator.Send(command, ct);
        return Ok(OkData(result));
    }

    // Xóa mềm câu hỏi (chỉ tác giả hoặc quản trị viên)
    [HttpDelete("{id:long}")]
    [Authorize] // Yêu cầu đăng nhập
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await mediator.Send(new DeleteQuestionCommand(UserId, id, IsPrivileged), ct);
        return Ok(new ApiResponse<object>(true, "Question post deleted successfully.", null));
    }

    // --- Câu trả lời (Answer) ---

    // Gửi câu trả lời mới cho câu hỏi
    [HttpPost("{id:long}/answers")]
    [Authorize(Roles = "Student,Alumni,SchoolRepresentative,CommunityModerator,Admin")] // Cho phép người dùng hợp lệ trả lời câu hỏi
    public async Task<IActionResult> CreateAnswer(long id, [FromBody] CreateAnswerRequest request, CancellationToken ct)
    {
        var command = new CreateAnswerCommand(UserId, id, request);
        var result = await mediator.Send(command, ct);

        await MentionParser.DispatchMentionsAsync(
            notificationDispatcher, request.Body, UserId, $"/questions/{id}", "QUESTION", id, ct);

        if (notificationDispatcher is not null)
        {
            await notificationDispatcher.BroadcastRoomEventAsync(
                $"post:QUESTION:{id}",
                "POST_LIVE_UPDATE",
                new { action = "ANSWER_CREATED", questionId = id, answerId = result.AnswerId, authorUserId = UserId },
                ct);
        }

        return Created($"/api/content/questions/{id}/answers/{result.AnswerId}", OkData(result));
    }

    // Lấy danh sách câu trả lời của một câu hỏi
    [HttpGet("{id:long}/answers")]
    public async Task<IActionResult> ListAnswers(long id, CancellationToken ct)
    {
        var query = new GetAnswersByQuestionQuery(OptionalUserId, id, IsPrivileged);
        var result = await mediator.Send(query, ct);
        return Ok(OkData(result));
    }

    // Cập nhật câu trả lời (chỉ tác giả hoặc quản trị viên)
    [HttpPut("{id:long}/answers/{answerId:long}")]
    [Authorize] // Yêu cầu đăng nhập
    public async Task<IActionResult> UpdateAnswer(long id, long answerId, [FromBody] UpdateAnswerRequest request, CancellationToken ct)
    {
        var command = new UpdateAnswerCommand(UserId, id, answerId, request, IsPrivileged);
        var result = await mediator.Send(command, ct);
        return Ok(OkData(result));
    }

    // Xóa mềm câu trả lời (chỉ tác giả hoặc quản trị viên)
    [HttpDelete("{id:long}/answers/{answerId:long}")]
    [Authorize] // Yêu cầu đăng nhập
    public async Task<IActionResult> DeleteAnswer(long id, long answerId, CancellationToken ct)
    {
        await mediator.Send(new DeleteAnswerCommand(UserId, id, answerId, IsPrivileged), ct);
        return Ok(new ApiResponse<object>(true, "Answer deleted successfully.", null));
    }

    // --- Đánh dấu câu trả lời hay nhất (Best Answer) ---

    // Chọn một câu trả lời làm câu trả lời hay nhất cho câu hỏi
    [HttpPut("{id:long}/best-answer/{answerId:long}")]
    [Authorize] // Yêu cầu đăng nhập (chủ câu hỏi hoặc quản trị viên)
    public async Task<IActionResult> MarkBestAnswer(long id, long answerId, CancellationToken ct)
    {
        var command = new MarkBestAnswerCommand(UserId, id, answerId, IsPrivileged);
        var result = await mediator.Send(command, ct);
        return Ok(OkData(result));
    }

    // Hủy đánh dấu câu trả lời hay nhất của câu hỏi
    [HttpDelete("{id:long}/best-answer")]
    [Authorize] // Yêu cầu đăng nhập (chủ câu hỏi hoặc quản trị viên)
    public async Task<IActionResult> UnmarkBestAnswer(long id, CancellationToken ct)
    {
        var command = new UnmarkBestAnswerCommand(UserId, id, IsPrivileged);
        var result = await mediator.Send(command, ct);
        return Ok(OkData(result));
    }

    // --- Bình luận câu hỏi (Question Comment) ---

    // Tạo bình luận mới trực tiếp trên câu hỏi
    [HttpPost("{id:long}/comments")]
    [Authorize(Roles = "Student,Alumni,SchoolRepresentative,CommunityModerator,Admin")] // Cho phép người dùng hợp lệ bình luận
    public async Task<IActionResult> CreateComment(long id, [FromBody] CreateCommentRequest request, CancellationToken ct)
    {
        var command = new CreateCommentCommand(UserId, id, null, request);
        var result = await mediator.Send(command, ct);

        await MentionParser.DispatchMentionsAsync(
            notificationDispatcher, request.Body, UserId, $"/questions/{id}", "QUESTION", id, ct);

        if (notificationDispatcher is not null)
        {
            await notificationDispatcher.BroadcastRoomEventAsync(
                $"post:QUESTION:{id}",
                "POST_LIVE_UPDATE",
                new { action = "COMMENT_CREATED", questionId = id, commentId = result.CommentId, authorUserId = UserId },
                ct);
        }

        return Created($"/api/content/questions/{id}/comments/{result.CommentId}", OkData(result));
    }

    // Lấy danh sách bình luận của một câu hỏi
    [HttpGet("{id:long}/comments")]
    public async Task<IActionResult> ListComments(long id, CancellationToken ct)
    {
        var query = new GetCommentsByQuestionQuery(OptionalUserId, id, IsPrivileged);
        var result = await mediator.Send(query, ct);
        return Ok(OkData(result));
    }

    // Đóng gói dữ liệu trả về theo định dạng ApiResponse thành công
    private static ApiResponse<T> OkData<T>(T data) => new(true, "Request completed successfully.", data);
}
