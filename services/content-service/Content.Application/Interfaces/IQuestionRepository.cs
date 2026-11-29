using Content.Application.DTOs.Questions;
using Content.Application.Features.Queries.Questions;
using Content.Domain.Entities;

namespace Content.Application.Interfaces;

// Giao diện kho lưu trữ cho câu hỏi, câu trả lời và bình luận trong mục Hỏi & Đáp (Q&A).
public interface IQuestionRepository
{
    // Câu hỏi
    void AddQuestion(Question question);
    Task<Question?> FindQuestionAsync(long id, CancellationToken ct);
    Task<Question?> FindQuestionWithDetailsAsync(long id, CancellationToken ct);
    Task SaveQuestionAsync(Question question, CancellationToken ct);
    Task<QuestionPage> ListQuestionsAsync(GetQuestionsListQuery query, CancellationToken ct);
    Task IncrementViewCountAsync(long questionId, CancellationToken ct);

    // Câu trả lời
    void AddAnswer(Answer answer);
    Task<Answer?> FindAnswerAsync(long id, CancellationToken ct);
    Task SaveAnswerAsync(Answer answer, CancellationToken ct);
    Task<IReadOnlyList<AnswerDto>> ListAnswersByQuestionAsync(GetAnswersByQuestionQuery query, CancellationToken ct);

    // Bình luận
    void AddComment(Comment comment);
    Task<Comment?> FindCommentAsync(long id, CancellationToken ct);
    Task SaveCommentAsync(Comment comment, CancellationToken ct);
    Task<IReadOnlyList<CommentDto>> ListCommentsByQuestionAsync(GetCommentsByQuestionQuery query, CancellationToken ct);
    Task<IReadOnlyList<CommentDto>> ListCommentsByAnswerAsync(GetCommentsByAnswerQuery query, CancellationToken ct);
}
