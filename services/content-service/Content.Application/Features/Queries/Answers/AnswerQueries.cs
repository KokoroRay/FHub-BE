using Content.Application.DTOs.Answers;
using MediatR;

namespace Content.Application.Features.Queries.Answers;

// Truy vấn danh sách câu trả lời có phân trang cho một câu hỏi.
public sealed record GetQuestionAnswersQuery(
    long UserId,
    long QuestionId,
    int PageNumber = 1,
    int PageSize = 20,
    bool IsPrivileged = false) : IRequest<AnswerPage>;

// Truy vấn chi tiết một câu trả lời theo ID.
public sealed record GetAnswerDetailQuery(
    long UserId,
    long QuestionId,
    long AnswerId,
    bool IsPrivileged = false) : IRequest<AnswerDetailDto>;

// Truy vấn chi tiết một câu hỏi theo ID.
public sealed record GetQuestionDetailQuery(
    long UserId,
    long QuestionId,
    bool IsPrivileged = false) : IRequest<QuestionDetailDto>;

