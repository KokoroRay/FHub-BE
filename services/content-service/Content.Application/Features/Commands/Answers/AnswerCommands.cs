using Content.Application.DTOs.Answers;
using MediatR;

namespace Content.Application.Features.Commands.Answers;

/// <summary>Command: post a new answer to an open question as an Alumni Expert.</summary>
public sealed record CreateExpertAnswerCommand(
    long AuthorUserId,
    long QuestionId,
    CreateExpertAnswerRequest Request) : IRequest<AnswerDetailDto>;

/// <summary>Command: update an existing Alumni Expert answer.</summary>
public sealed record UpdateExpertAnswerCommand(
    long RequestingUserId,
    long QuestionId,
    long AnswerId,
    UpdateExpertAnswerRequest Request) : IRequest<AnswerDetailDto>;

/// <summary>Command: soft-delete an existing Alumni Expert answer.</summary>
public sealed record DeleteExpertAnswerCommand(
    long RequestingUserId,
    long QuestionId,
    long AnswerId) : IRequest;

/// <summary>Command: create a new question in the Q&amp;A knowledge base.</summary>
public sealed record CreateQuestionCommand(
    long AuthorUserId,
    CreateQuestionRequest Request) : IRequest<QuestionDetailDto>;

