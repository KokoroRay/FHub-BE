using Content.Application.DTOs.Questions;
using MediatR;

namespace Content.Application.Features.Queries.Questions;

// Truy vấn danh sách câu hỏi có phân trang, tìm kiếm và bộ lọc.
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

// Truy vấn chi tiết một câu hỏi theo ID.
public sealed record GetQuestionDetailQuery(
    long? CurrentUserId,
    long QuestionId,
    bool IsPrivileged = false) : IRequest<QuestionDetailDto>;

// Truy vấn danh sách câu trả lời thuộc một câu hỏi.
public sealed record GetAnswersByQuestionQuery(
    long? CurrentUserId,
    long QuestionId,
    bool IsPrivileged = false) : IRequest<IReadOnlyList<AnswerDto>>;

// Truy vấn danh sách bình luận thuộc một câu hỏi.
public sealed record GetCommentsByQuestionQuery(
    long? CurrentUserId,
    long QuestionId,
    bool IsPrivileged = false) : IRequest<IReadOnlyList<CommentDto>>;

// Truy vấn danh sách bình luận thuộc một câu trả lời.
public sealed record GetCommentsByAnswerQuery(
    long? CurrentUserId,
    long AnswerId,
    bool IsPrivileged = false) : IRequest<IReadOnlyList<CommentDto>>;
