using Content.Application.DTOs.Questions;
using Content.Application.Features.Commands.Questions;
using Content.Application.Interfaces;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Queries.Questions;

public sealed class QuestionQueryHandlers(IQuestionRepository repository) :
    IRequestHandler<GetQuestionsListQuery, QuestionPage>,
    IRequestHandler<GetQuestionDetailQuery, QuestionDetailDto>,
    IRequestHandler<GetAnswersByQuestionQuery, IReadOnlyList<AnswerDto>>,
    IRequestHandler<GetCommentsByQuestionQuery, IReadOnlyList<CommentDto>>,
    IRequestHandler<GetCommentsByAnswerQuery, IReadOnlyList<CommentDto>>
{
    public async Task<QuestionPage> Handle(GetQuestionsListQuery request, CancellationToken ct)
    {
        return await repository.ListQuestionsAsync(request, ct);
    }

    public async Task<QuestionDetailDto> Handle(GetQuestionDetailQuery request, CancellationToken ct)
    {
        var question = await repository.FindQuestionWithDetailsAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue)
        {
            throw new QuestionException("NOT_FOUND", "Question not found.");
        }

        if (question.Status == "HIDDEN" && !request.IsPrivileged && (!request.CurrentUserId.HasValue || request.CurrentUserId.Value != question.AuthorUserId))
        {
            throw new QuestionException("NOT_FOUND", "Question not found.");
        }

        await repository.IncrementViewCountAsync(question.QuestionId, ct);
        question.ViewCount++;

        return QuestionCommandHandlers.MapDetail(question, request.CurrentUserId, request.IsPrivileged);
    }

    public async Task<IReadOnlyList<AnswerDto>> Handle(GetAnswersByQuestionQuery request, CancellationToken ct)
    {
        var question = await repository.FindQuestionAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue)
        {
            throw new QuestionException("NOT_FOUND", "Question not found.");
        }

        return await repository.ListAnswersByQuestionAsync(request, ct);
    }

    public async Task<IReadOnlyList<CommentDto>> Handle(GetCommentsByQuestionQuery request, CancellationToken ct)
    {
        var question = await repository.FindQuestionAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue)
        {
            throw new QuestionException("NOT_FOUND", "Question not found.");
        }

        return await repository.ListCommentsByQuestionAsync(request, ct);
    }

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
