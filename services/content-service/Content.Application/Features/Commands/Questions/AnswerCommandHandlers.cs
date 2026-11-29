using Content.Application.DTOs.Questions;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Commands.Questions;

// Xử lý các lệnh tạo, sửa, xóa câu trả lời và đánh dấu/gỡ câu trả lời hay nhất (Best Answer).
public sealed class AnswerCommandHandlers(
    IQuestionRepository repository,
    TimeProvider clock) :
    IRequestHandler<CreateAnswerCommand, AnswerDto>,
    IRequestHandler<UpdateAnswerCommand, AnswerDto>,
    IRequestHandler<DeleteAnswerCommand>,
    IRequestHandler<MarkBestAnswerCommand, QuestionDetailDto>,
    IRequestHandler<UnmarkBestAnswerCommand, QuestionDetailDto>
{
    private DateTime Now => DateTime.SpecifyKind(clock.GetUtcNow().UtcDateTime, DateTimeKind.Unspecified);

    // Tạo câu trả lời mới cho câu hỏi đang mở.
    public async Task<AnswerDto> Handle(CreateAnswerCommand request, CancellationToken ct)
    {
        // Kiểm tra câu hỏi tồn tại và chưa bị khóa/đóng thảo luận
        var question = await repository.FindQuestionAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue)
        {
            throw new QuestionException("NOT_FOUND", "Question not found.");
        }

        if (question.AreCommentsLocked || question.Status == "CLOSED")
        {
            throw new QuestionException("DISCUSSION_LOCKED", "Discussion is locked for new answers.");
        }

        // Lưu câu trả lời mới và trả về DTO
        var answer = new Answer
        {
            QuestionId = request.QuestionId,
            AuthorUserId = request.UserId,
            Body = request.Request.Body.Trim(),
            IsAnonymous = request.Request.IsAnonymous,
            IsModeratorVerified = false,
            Status = "PUBLISHED",
            CreatedAt = Now,
            UpdatedAt = Now
        };

        repository.AddAnswer(answer);
        await repository.SaveAnswerAsync(answer, ct);

        return MapAnswer(answer, question.BestAnswerId, request.UserId, isPrivileged: false);
    }

    // Cập nhật câu trả lời hiện có.
    public async Task<AnswerDto> Handle(UpdateAnswerCommand request, CancellationToken ct)
    {
        // Tìm câu trả lời và kiểm tra quyền chỉnh sửa cũng như trạng thái khóa thảo luận
        var answer = await repository.FindAnswerAsync(request.AnswerId, ct);
        if (answer is null || answer.DeletedAt.HasValue)
        {
            throw new QuestionException("NOT_FOUND", "Answer not found.");
        }

        if (answer.QuestionId != request.QuestionId)
        {
            throw new QuestionException("NOT_FOUND", "Answer does not belong to this question.");
        }

        if (answer.AuthorUserId != request.UserId && !request.IsPrivileged)
        {
            throw new QuestionException("FORBIDDEN", "Only the author or authorized staff can update this answer.");
        }

        if (answer.Question.AreCommentsLocked && !request.IsPrivileged)
        {
            throw new QuestionException("DISCUSSION_LOCKED", "Discussion is locked.");
        }

        answer.Body = request.Request.Body.Trim();
        if (request.Request.IsAnonymous.HasValue)
        {
            answer.IsAnonymous = request.Request.IsAnonymous.Value;
        }

        answer.UpdatedAt = Now;
        await repository.SaveAnswerAsync(answer, ct);

        return MapAnswer(answer, answer.Question.BestAnswerId, request.UserId, request.IsPrivileged);
    }

    // Xóa mềm câu trả lời và tự động mở lại câu hỏi nếu đây là Best Answer.
    public async Task Handle(DeleteAnswerCommand request, CancellationToken ct)
    {
        var answer = await repository.FindAnswerAsync(request.AnswerId, ct);
        if (answer is null || answer.DeletedAt.HasValue)
        {
            throw new QuestionException("NOT_FOUND", "Answer not found.");
        }

        if (answer.QuestionId != request.QuestionId)
        {
            throw new QuestionException("NOT_FOUND", "Answer does not belong to this question.");
        }

        if (answer.AuthorUserId != request.UserId && !request.IsPrivileged)
        {
            throw new QuestionException("FORBIDDEN", "Only the author or authorized staff can delete this answer.");
        }

        answer.DeletedAt = Now;
        answer.UpdatedAt = Now;

        // Nếu câu trả lời bị xóa đang là Best Answer thì gỡ liên kết và đưa câu hỏi về trạng thái OPEN
        if (answer.Question.BestAnswerId == answer.AnswerId)
        {
            answer.Question.BestAnswerId = null;
            if (answer.Question.Status == "RESOLVED")
            {
                answer.Question.Status = "OPEN";
                answer.Question.ResolvedAt = null;
            }
            answer.Question.UpdatedAt = Now;
            await repository.SaveQuestionAsync(answer.Question, ct);
        }

        await repository.SaveAnswerAsync(answer, ct);
    }

    // Đánh dấu một câu trả lời là Best Answer và chuyển câu hỏi sang trạng thái RESOLVED.
    public async Task<QuestionDetailDto> Handle(MarkBestAnswerCommand request, CancellationToken ct)
    {
        var question = await repository.FindQuestionWithDetailsAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue)
        {
            throw new QuestionException("NOT_FOUND", "Question not found.");
        }

        if (question.AuthorUserId != request.UserId && !request.IsPrivileged)
        {
            throw new QuestionException("FORBIDDEN", "Only the question author can mark the best answer.");
        }

        var answer = await repository.FindAnswerAsync(request.AnswerId, ct);
        if (answer is null || answer.DeletedAt.HasValue || answer.QuestionId != question.QuestionId)
        {
            throw new QuestionException("NOT_FOUND", "Answer not found for this question.");
        }

        question.BestAnswerId = request.AnswerId;
        question.Status = "RESOLVED";
        question.ResolvedAt = Now;
        question.UpdatedAt = Now;
        question.BestAnswer = answer;

        await repository.SaveQuestionAsync(question, ct);

        return QuestionCommandHandlers.MapDetail(question, request.UserId, request.IsPrivileged);
    }

    // Gỡ đánh dấu Best Answer và mở lại trạng thái câu hỏi (OPEN).
    public async Task<QuestionDetailDto> Handle(UnmarkBestAnswerCommand request, CancellationToken ct)
    {
        var question = await repository.FindQuestionWithDetailsAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue)
        {
            throw new QuestionException("NOT_FOUND", "Question not found.");
        }

        if (question.AuthorUserId != request.UserId && !request.IsPrivileged)
        {
            throw new QuestionException("FORBIDDEN", "Only the question author can unmark the best answer.");
        }

        question.BestAnswerId = null;
        if (question.Status == "RESOLVED")
        {
            question.Status = "OPEN";
        }
        question.ResolvedAt = null;
        question.UpdatedAt = Now;
        question.BestAnswer = null;

        await repository.SaveQuestionAsync(question, ct);

        return QuestionCommandHandlers.MapDetail(question, request.UserId, request.IsPrivileged);
    }

    public static AnswerDto MapAnswer(Answer a, long? bestAnswerId, long? currentUserId = null, bool isPrivileged = false)
    {
        var isAuthor = currentUserId.HasValue && currentUserId.Value == a.AuthorUserId;
        var canViewAuthor = !a.IsAnonymous || isAuthor || isPrivileged;
        var authorId = canViewAuthor ? (long?)a.AuthorUserId : null;
        var authorName = canViewAuthor ? null : "Sinh viên ẩn danh";

        return new AnswerDto(
            a.AnswerId,
            a.QuestionId,
            authorId,
            authorName,
            a.Body,
            a.IsAnonymous,
            a.IsModeratorVerified,
            a.VerifiedByStaffId,
            a.VerifiedAt,
            a.Status,
            a.AnswerId == bestAnswerId,
            a.CreatedAt,
            a.UpdatedAt,
            a.Comments?.Count(c => c.DeletedAt == null) ?? 0);
    }
}
