using Content.Application.DTOs.Answers;
using Content.Application.Features.Commands.Answers;
using Content.Application.Interfaces;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Queries.Answers;

// Xử lý các truy vấn đọc dữ liệu cho hệ thống Hỏi & Đáp (Q&A).
public sealed class AnswerQueryHandlers(
    IAnswerRepository repository,
    IRichTextSanitizer sanitizer) :
    IRequestHandler<GetQuestionAnswersQuery, AnswerPage>,
    IRequestHandler<GetAnswerDetailQuery, AnswerDetailDto>,
    IRequestHandler<GetQuestionDetailQuery, QuestionDetailDto>
{
    // Lấy danh sách câu trả lời theo câu hỏi (ẩn nếu câu hỏi đã xóa hoặc bị ẩn)
    public async Task<AnswerPage> Handle(GetQuestionAnswersQuery request, CancellationToken ct)
    {
        if (request.UserId <= 0 || request.QuestionId <= 0)
            throw new AnswerException("VALIDATION_ERROR", "UserId and QuestionId must be positive integers.");

        var question = await repository.FindQuestionAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue || question.Status == "HIDDEN")
            throw new AnswerException("NOT_FOUND", "Question not found.");

        return await repository.ListAnswersAsync(request, ct);
    }

    // Lấy chi tiết một câu trả lời đã xuất bản và ẩn tác giả nếu đăng ẩn danh
    public async Task<AnswerDetailDto> Handle(GetAnswerDetailQuery request, CancellationToken ct)
    {
        if (request.UserId <= 0 || request.QuestionId <= 0 || request.AnswerId <= 0)
            throw new AnswerException("VALIDATION_ERROR", "UserId, QuestionId, and AnswerId must be positive integers.");

        var answer = await repository.FindAnswerAsync(request.AnswerId, ct);
        if (answer is null || answer.DeletedAt.HasValue || answer.QuestionId != request.QuestionId || answer.Status != "PUBLISHED")
            throw new AnswerException("NOT_FOUND", "Answer not found.");

        // Chỉ hiển thị AuthorUserId nếu không ẩn danh, là chính tác giả hoặc có quyền đặc biệt
        var canViewAuthor = !answer.IsAnonymous || answer.AuthorUserId == request.UserId || request.IsPrivileged;
        return ExpertAnswerCommandHandlers.MapAnswer(answer) with
        {
            AuthorUserId = canViewAuthor ? answer.AuthorUserId : null,
            Body = sanitizer.Sanitize(answer.Body)
        };
    }

    // Lấy chi tiết câu hỏi và làm sạch nội dung HTML trước khi trả về
    public async Task<QuestionDetailDto> Handle(GetQuestionDetailQuery request, CancellationToken ct)
    {
        if (request.UserId <= 0 || request.QuestionId <= 0)
            throw new AnswerException("VALIDATION_ERROR", "UserId and QuestionId must be positive integers.");

        var question = await repository.FindQuestionAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue || question.Status == "HIDDEN")
            throw new AnswerException("NOT_FOUND", "Question not found.");

        // Chỉ hiển thị AuthorUserId nếu không ẩn danh, là chính tác giả hoặc có quyền đặc biệt
        var canViewAuthor = !question.IsAnonymous || question.AuthorUserId == request.UserId || request.IsPrivileged;
        return ExpertAnswerCommandHandlers.MapQuestion(question) with
        {
            AuthorUserId = canViewAuthor ? question.AuthorUserId : null,
            Body = sanitizer.Sanitize(question.Body)
        };
    }
}

