using Content.Application.DTOs.Questions;
using MediatR;

namespace Content.Application.Features.Commands.Questions;

public sealed record CreateQuestionCommand(
    long UserId,
    CreateQuestionRequest Request) : IRequest<QuestionDetailDto>;

public sealed record UpdateQuestionCommand(
    long UserId,
    long QuestionId,
    UpdateQuestionRequest Request,
    bool IsPrivileged = false) : IRequest<QuestionDetailDto>;

public sealed record DeleteQuestionCommand(
    long UserId,
    long QuestionId,
    bool IsPrivileged = false) : IRequest;

public sealed record CreateAnswerCommand(
    long UserId,
    long QuestionId,
    CreateAnswerRequest Request) : IRequest<AnswerDto>;

public sealed record UpdateAnswerCommand(
    long UserId,
    long QuestionId,
    long AnswerId,
    UpdateAnswerRequest Request,
    bool IsPrivileged = false) : IRequest<AnswerDto>;

public sealed record DeleteAnswerCommand(
    long UserId,
    long QuestionId,
    long AnswerId,
    bool IsPrivileged = false) : IRequest;

public sealed record MarkBestAnswerCommand(
    long UserId,
    long QuestionId,
    long AnswerId,
    bool IsPrivileged = false) : IRequest<QuestionDetailDto>;

public sealed record UnmarkBestAnswerCommand(
    long UserId,
    long QuestionId,
    bool IsPrivileged = false) : IRequest<QuestionDetailDto>;

public sealed record CreateCommentCommand(
    long UserId,
    long? QuestionId,
    long? AnswerId,
    CreateCommentRequest Request) : IRequest<CommentDto>;

public sealed record UpdateCommentCommand(
    long UserId,
    long CommentId,
    UpdateCommentRequest Request,
    bool IsPrivileged = false) : IRequest<CommentDto>;

public sealed record DeleteCommentCommand(
    long UserId,
    long CommentId,
    bool IsPrivileged = false) : IRequest;
