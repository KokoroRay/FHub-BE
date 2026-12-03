using Content.Application.DTOs.Answers;
using Content.Application.Features.Commands.Answers;
using Content.Application.Interfaces;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Queries.Answers;

/// <summary>
/// Handles read operations for Question &amp; Answer knowledge base.
/// </summary>
public sealed class AnswerQueryHandlers(
    IAnswerRepository repository,
    IRichTextSanitizer sanitizer) :
    IRequestHandler<GetQuestionAnswersQuery, AnswerPage>,
    IRequestHandler<GetAnswerDetailQuery, AnswerDetailDto>,
    IRequestHandler<GetQuestionDetailQuery, QuestionDetailDto>
{
    public async Task<AnswerPage> Handle(GetQuestionAnswersQuery request, CancellationToken ct)
    {
        if (request.UserId <= 0 || request.QuestionId <= 0)
            throw new AnswerException("VALIDATION_ERROR", "UserId and QuestionId must be positive integers.");

        var question = await repository.FindQuestionAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue || question.Status == "HIDDEN")
            throw new AnswerException("NOT_FOUND", "Question not found.");

        return await repository.ListAnswersAsync(request, ct);
    }

    public async Task<AnswerDetailDto> Handle(GetAnswerDetailQuery request, CancellationToken ct)
    {
        if (request.UserId <= 0 || request.QuestionId <= 0 || request.AnswerId <= 0)
            throw new AnswerException("VALIDATION_ERROR", "UserId, QuestionId, and AnswerId must be positive integers.");

        var answer = await repository.FindAnswerAsync(request.AnswerId, ct);
        if (answer is null || answer.DeletedAt.HasValue || answer.QuestionId != request.QuestionId || answer.Status != "PUBLISHED")
            throw new AnswerException("NOT_FOUND", "Answer not found.");

        var canViewAuthor = !answer.IsAnonymous || answer.AuthorUserId == request.UserId || request.IsPrivileged;
        return AnswerCommandHandlers.MapAnswer(answer) with
        {
            AuthorUserId = canViewAuthor ? answer.AuthorUserId : null,
            Body = sanitizer.Sanitize(answer.Body)
        };
    }

    public async Task<QuestionDetailDto> Handle(GetQuestionDetailQuery request, CancellationToken ct)
    {
        if (request.UserId <= 0 || request.QuestionId <= 0)
            throw new AnswerException("VALIDATION_ERROR", "UserId and QuestionId must be positive integers.");

        var question = await repository.FindQuestionAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue || question.Status == "HIDDEN")
            throw new AnswerException("NOT_FOUND", "Question not found.");

        var canViewAuthor = !question.IsAnonymous || question.AuthorUserId == request.UserId || request.IsPrivileged;
        return AnswerCommandHandlers.MapQuestion(question) with
        {
            AuthorUserId = canViewAuthor ? question.AuthorUserId : null,
            Body = sanitizer.Sanitize(question.Body)
        };
    }
}

