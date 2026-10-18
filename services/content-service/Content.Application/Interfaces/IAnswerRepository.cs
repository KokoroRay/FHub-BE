using Content.Application.DTOs.Answers;
using Content.Application.Features.Queries.Answers;
using Content.Domain.Entities;

namespace Content.Application.Interfaces;

public interface IAnswerRepository
{
    Task<Question?> FindQuestionAsync(long questionId, CancellationToken ct);
    void AddQuestion(Question question);
    Task SaveQuestionAsync(Question question, CancellationToken ct);

    Task<Answer?> FindAnswerAsync(long answerId, CancellationToken ct);
    void AddAnswer(Answer answer);
    Task SaveAnswerAsync(Answer answer, CancellationToken ct);
    Task<AnswerPage> ListAnswersAsync(GetQuestionAnswersQuery request, CancellationToken ct);
}

