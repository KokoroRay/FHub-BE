using Content.Application.DTOs.Answers;
using MediatR;

namespace Content.Application.Features.Queries.Answers;

public sealed record GetQuestionAnswersQuery(
    long UserId,
    long QuestionId,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<AnswerPage>;

public sealed record GetAnswerDetailQuery(
    long UserId,
    long QuestionId,
    long AnswerId) : IRequest<AnswerDetailDto>;

public sealed record GetQuestionDetailQuery(
    long UserId,
    long QuestionId) : IRequest<QuestionDetailDto>;

