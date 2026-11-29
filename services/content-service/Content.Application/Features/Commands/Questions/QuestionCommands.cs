using Content.Application.DTOs.Questions;
using MediatR;

namespace Content.Application.Features.Commands.Questions;

// Lệnh tạo câu hỏi mới.
public sealed record CreateQuestionCommand(
    long UserId,
    CreateQuestionRequest Request) : IRequest<QuestionDetailDto>;

// Lệnh cập nhật câu hỏi hiện có.
public sealed record UpdateQuestionCommand(
    long UserId,
    long QuestionId,
    UpdateQuestionRequest Request,
    bool IsPrivileged = false) : IRequest<QuestionDetailDto>;

// Lệnh xóa mềm câu hỏi.
public sealed record DeleteQuestionCommand(
    long UserId,
    long QuestionId,
    bool IsPrivileged = false) : IRequest;

// Lệnh tạo câu trả lời mới cho câu hỏi.
public sealed record CreateAnswerCommand(
    long UserId,
    long QuestionId,
    CreateAnswerRequest Request) : IRequest<AnswerDto>;

// Lệnh cập nhật câu trả lời hiện có.
public sealed record UpdateAnswerCommand(
    long UserId,
    long QuestionId,
    long AnswerId,
    UpdateAnswerRequest Request,
    bool IsPrivileged = false) : IRequest<AnswerDto>;

// Lệnh xóa mềm câu trả lời.
public sealed record DeleteAnswerCommand(
    long UserId,
    long QuestionId,
    long AnswerId,
    bool IsPrivileged = false) : IRequest;

// Lệnh đánh dấu câu trả lời hay nhất (Best Answer) cho câu hỏi.
public sealed record MarkBestAnswerCommand(
    long UserId,
    long QuestionId,
    long AnswerId,
    bool IsPrivileged = false) : IRequest<QuestionDetailDto>;

// Lệnh gỡ đánh dấu câu trả lời hay nhất khỏi câu hỏi.
public sealed record UnmarkBestAnswerCommand(
    long UserId,
    long QuestionId,
    bool IsPrivileged = false) : IRequest<QuestionDetailDto>;

// Lệnh tạo bình luận mới cho câu hỏi hoặc câu trả lời.
public sealed record CreateCommentCommand(
    long UserId,
    long? QuestionId,
    long? AnswerId,
    CreateCommentRequest Request) : IRequest<CommentDto>;

// Lệnh cập nhật nội dung bình luận hiện có.
public sealed record UpdateCommentCommand(
    long UserId,
    long CommentId,
    UpdateCommentRequest Request,
    bool IsPrivileged = false) : IRequest<CommentDto>;

// Lệnh xóa mềm bình luận.
public sealed record DeleteCommentCommand(
    long UserId,
    long CommentId,
    bool IsPrivileged = false) : IRequest;
