using Content.Application.DTOs.Questions;
using Content.Application.Features.Commands.Questions;
using Content.Application.Interfaces;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Queries.Questions;

// Xử lý các truy vấn đọc dữ liệu cho câu hỏi, câu trả lời và bình luận.
public sealed class QuestionQueryHandlers(IQuestionRepository repository) :
    IRequestHandler<GetQuestionsListQuery, QuestionPage>,
    IRequestHandler<GetQuestionDetailQuery, QuestionDetailDto>,
    IRequestHandler<GetAnswersByQuestionQuery, IReadOnlyList<AnswerDto>>,
    IRequestHandler<GetCommentsByQuestionQuery, IReadOnlyList<CommentDto>>,
    IRequestHandler<GetCommentsByAnswerQuery, IReadOnlyList<CommentDto>>
{
    // Lấy danh sách câu hỏi có phân trang và bộ lọc
    public async Task<QuestionPage> Handle(GetQuestionsListQuery request, CancellationToken ct)
    {
        return await repository.ListQuestionsAsync(request, ct);
    }

    // Lấy chi tiết câu hỏi và tăng lượt xem (ẩn bài bị từ chối/ẩn với người dùng thường)
    public async Task<QuestionDetailDto> Handle(GetQuestionDetailQuery request, CancellationToken ct)
    {
        var question = await repository.FindQuestionWithDetailsAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue)
        {
            throw new QuestionException("NOT_FOUND", "Question not found.");
        }

        var isAuthor = request.CurrentUserId.HasValue && request.CurrentUserId.Value == question.AuthorUserId;
        if (!request.IsPrivileged && !isAuthor && question.Status is not ("OPEN" or "RESOLVED" or "CLOSED"))
        {
            throw new QuestionException("NOT_FOUND", "Question not found.");
        }

        // Tăng lượt xem câu hỏi trong DB và đồng bộ lại biến cục bộ
        await repository.IncrementViewCountAsync(question.QuestionId, ct);
        await repository.IncrementViewCountAsync(question.QuestionId, ct);
        question.ViewCount++;

        return QuestionCommandHandlers.MapDetail(question, request.CurrentUserId, request.IsPrivileged);
    }

    // Lấy danh sách câu trả lời theo câu hỏi
    public async Task<IReadOnlyList<AnswerDto>> Handle(GetAnswersByQuestionQuery request, CancellationToken ct)
    {
        var question = await repository.FindQuestionAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue)
        {
            throw new QuestionException("NOT_FOUND", "Question not found.");
        }

        return await repository.ListAnswersByQuestionAsync(request, ct);
    }

    // Lấy danh sách bình luận thuộc về câu hỏi
    public async Task<IReadOnlyList<CommentDto>> Handle(GetCommentsByQuestionQuery request, CancellationToken ct)
    {
        var question = await repository.FindQuestionAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue)
        {
            throw new QuestionException("NOT_FOUND", "Question not found.");
        }

        return await repository.ListCommentsByQuestionAsync(request, ct);
    }

    // Lấy danh sách bình luận thuộc về câu trả lời
    public async Task<IReadOnlyList<CommentDto>> Handle(GetCommentsByAnswerQuery request, CancellationToken ct)
    {
        var answer = await repository.FindAnswerAsync(request.AnswerId, ct);
        if (answer is null || answer.DeletedAt.HasValue)
        {
            throw new QuestionException("NOT_FOUND", "Answer not found.");
        }

        return await repository.ListCommentsByAnswerAsync(request, ct);
    }
}
