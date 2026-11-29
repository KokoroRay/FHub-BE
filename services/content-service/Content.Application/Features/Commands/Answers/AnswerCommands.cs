using Content.Application.DTOs.Answers;
using MediatR;

namespace Content.Application.Features.Commands.Answers;

// Lệnh đăng câu trả lời mới cho câu hỏi đang mở với tư cách Alumni Expert.
public sealed record CreateExpertAnswerCommand(
    long AuthorUserId,
    long QuestionId,
    CreateExpertAnswerRequest Request) : IRequest<AnswerDetailDto>;

// Lệnh cập nhật câu trả lời hiện có của Alumni Expert.
public sealed record UpdateExpertAnswerCommand(
    long RequestingUserId,
    long QuestionId,
    long AnswerId,
    UpdateExpertAnswerRequest Request) : IRequest<AnswerDetailDto>;

// Lệnh xóa mềm câu trả lời hiện có của Alumni Expert.
public sealed record DeleteExpertAnswerCommand(
    long RequestingUserId,
    long QuestionId,
    long AnswerId) : IRequest;

// Lệnh tạo câu hỏi mới trong kho tri thức hỏi đáp (Q&A).
public sealed record CreateQuestionCommand(
    long AuthorUserId,
    CreateQuestionRequest Request) : IRequest<QuestionDetailDto>;

