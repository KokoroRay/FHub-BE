using Content.Application.DTOs.Questions;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Commands.Questions;

// Xử lý các lệnh tạo, cập nhật và xóa mềm bình luận cho câu hỏi hoặc câu trả lời.
public sealed class CommentCommandHandlers(
    IQuestionRepository repository,
    TimeProvider clock) :
    IRequestHandler<CreateCommentCommand, CommentDto>,
    IRequestHandler<UpdateCommentCommand, CommentDto>,
    IRequestHandler<DeleteCommentCommand>
{
    private DateTime Now => DateTime.SpecifyKind(clock.GetUtcNow().UtcDateTime, DateTimeKind.Unspecified);

    // Tạo bình luận mới cho câu hỏi hoặc câu trả lời (hỗ trợ trả lời bình luận cha).
    public async Task<CommentDto> Handle(CreateCommentCommand request, CancellationToken ct)
    {
        long? questionId = request.QuestionId;
        long? answerId = request.AnswerId;

        // Xác thực mục tiêu bình luận (câu trả lời hoặc câu hỏi) tồn tại và chưa khóa thảo luận
        if (answerId.HasValue)
        {
            var answer = await repository.FindAnswerAsync(answerId.Value, ct);
            if (answer is null || answer.DeletedAt.HasValue)
            {
                throw new QuestionException("NOT_FOUND", "Answer not found.");
            }

            if (answer.Question.AreCommentsLocked || answer.Question.Status == "CLOSED")
            {
                throw new QuestionException("DISCUSSION_LOCKED", "Discussion is locked for comments.");
            }

            questionId ??= answer.QuestionId;
        }
        else if (questionId.HasValue)
        {
            var question = await repository.FindQuestionAsync(questionId.Value, ct);
            if (question is null || question.DeletedAt.HasValue)
            {
                throw new QuestionException("NOT_FOUND", "Question not found.");
            }

            if (question.AreCommentsLocked || question.Status == "CLOSED")
            {
                throw new QuestionException("DISCUSSION_LOCKED", "Discussion is locked for comments.");
            }
        }
        else
        {
            throw new QuestionException("BAD_REQUEST", "Either QuestionId or AnswerId must be specified.");
        }

        // Kiểm tra bình luận cha nếu đây là phản hồi (reply)
        if (request.Request.ParentCommentId.HasValue)
        {
            var parent = await repository.FindCommentAsync(request.Request.ParentCommentId.Value, ct);
            if (parent is null || parent.DeletedAt.HasValue)
            {
                throw new QuestionException("NOT_FOUND", "Parent comment not found.");
            }
        }

        // Khởi tạo và lưu bình luận mới
        var comment = new Comment
        {
            QuestionId = questionId,
            AnswerId = answerId,
            AuthorUserId = request.UserId,
            ParentCommentId = request.Request.ParentCommentId,
            Body = request.Request.Body.Trim(),
            IsAnonymous = request.Request.IsAnonymous,
            Status = "PUBLISHED",
            CreatedAt = Now,
            UpdatedAt = Now
        };

        repository.AddComment(comment);
        await repository.SaveCommentAsync(comment, ct);

        return MapComment(comment, request.UserId, isPrivileged: false);
    }

    // Cập nhật nội dung bình luận (chỉ tác giả hoặc nhân viên có quyền).
    public async Task<CommentDto> Handle(UpdateCommentCommand request, CancellationToken ct)
    {
        var comment = await repository.FindCommentAsync(request.CommentId, ct);
        if (comment is null || comment.DeletedAt.HasValue)
        {
            throw new QuestionException("NOT_FOUND", "Comment not found.");
        }

        if (comment.AuthorUserId != request.UserId && !request.IsPrivileged)
        {
            throw new QuestionException("FORBIDDEN", "Only the author or authorized staff can update this comment.");
        }

        if (comment.Question != null && comment.Question.AreCommentsLocked && !request.IsPrivileged)
        {
            throw new QuestionException("DISCUSSION_LOCKED", "Discussion is locked.");
        }

        comment.Body = request.Request.Body.Trim();
        if (request.Request.IsAnonymous.HasValue)
        {
            comment.IsAnonymous = request.Request.IsAnonymous.Value;
        }

        comment.UpdatedAt = Now;
        await repository.SaveCommentAsync(comment, ct);

        return MapComment(comment, request.UserId, request.IsPrivileged);
    }

    // Xóa mềm bình luận (chỉ tác giả hoặc nhân viên có quyền).
    public async Task Handle(DeleteCommentCommand request, CancellationToken ct)
    {
        var comment = await repository.FindCommentAsync(request.CommentId, ct);
        if (comment is null || comment.DeletedAt.HasValue)
        {
            throw new QuestionException("NOT_FOUND", "Comment not found.");
        }

        if (comment.AuthorUserId != request.UserId && !request.IsPrivileged)
        {
            throw new QuestionException("FORBIDDEN", "Only the author or authorized staff can delete this comment.");
        }

        comment.DeletedAt = Now;
        comment.UpdatedAt = Now;

        await repository.SaveCommentAsync(comment, ct);
    }

    public static CommentDto MapComment(Comment c, long? currentUserId = null, bool isPrivileged = false)
    {
        var isAuthor = currentUserId.HasValue && currentUserId.Value == c.AuthorUserId;
        var canViewAuthor = !c.IsAnonymous || isAuthor || isPrivileged;
        var authorId = canViewAuthor ? (long?)c.AuthorUserId : null;
        var authorName = canViewAuthor ? null : "Sinh viên ẩn danh";

        return new CommentDto(
            c.CommentId,
            c.QuestionId,
            c.AnswerId,
            authorId,
            authorName,
            c.ParentCommentId,
            c.Body,
            c.IsAnonymous,
            c.Status,
            c.CreatedAt,
            c.UpdatedAt,
            null);
    }
}
