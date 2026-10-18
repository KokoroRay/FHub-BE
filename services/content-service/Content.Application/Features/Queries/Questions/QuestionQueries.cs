using Content.Application.DTOs.Questions;
using MediatR;

namespace Content.Application.Features.Queries.Questions;

public sealed record GetQuestionsListQuery(
    long? CurrentUserId,
    long? CourseId = null,
    string? Status = null,
    long? SemanticTagId = null,
    bool Mine = false,
    string? Search = null,
    string? SortBy = null,
    int PageNumber = 1,
    int PageSize = 20,
    bool IsPrivileged = false) : IRequest<QuestionPage>;

public sealed record GetQuestionDetailQuery(
    long? CurrentUserId,
    long QuestionId,
    bool IsPrivileged = false) : IRequest<QuestionDetailDto>;

public sealed record GetAnswersByQuestionQuery(
    long? CurrentUserId,
    long QuestionId,
    bool IsPrivileged = false) : IRequest<IReadOnlyList<AnswerDto>>;

public sealed record GetCommentsByQuestionQuery(
    long? CurrentUserId,
    long QuestionId,
    bool IsPrivileged = false) : IRequest<IReadOnlyList<CommentDto>>;

public sealed record GetCommentsByAnswerQuery(
    long? CurrentUserId,
    long AnswerId,
    bool IsPrivileged = false) : IRequest<IReadOnlyList<CommentDto>>;
