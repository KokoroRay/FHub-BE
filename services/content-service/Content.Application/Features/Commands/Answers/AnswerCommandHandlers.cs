using Content.Application.DTOs.Answers;
using Content.Application.Interfaces;
using Content.Application.Validators.Answers;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Commands.Answers;

/// <summary>
/// Handles write operations for answering questions as an Alumni Expert and creating Q&amp;A questions.
/// </summary>
public sealed class AnswerCommandHandlers(
    IAnswerRepository repository,
    IRichTextSanitizer sanitizer,
    TimeProvider clock) :
    IRequestHandler<CreateExpertAnswerCommand, AnswerDetailDto>,
    IRequestHandler<UpdateExpertAnswerCommand, AnswerDetailDto>,
    IRequestHandler<DeleteExpertAnswerCommand>,
    IRequestHandler<CreateQuestionCommand, QuestionDetailDto>
{
    private DateTime Now => DateTime.SpecifyKind(clock.GetUtcNow().UtcDateTime, DateTimeKind.Unspecified);

    // ─── Create Expert Answer ────────────────────────────────────────────────

    public async Task<AnswerDetailDto> Handle(CreateExpertAnswerCommand request, CancellationToken ct)
    {
        if (request.AuthorUserId <= 0)
            throw new AnswerException("VALIDATION_ERROR", "AuthorUserId must be a positive integer.");

        if (request.QuestionId <= 0)
            throw new AnswerException("VALIDATION_ERROR", "QuestionId must be a positive integer.");

        var req = request.Request ?? throw new AnswerException("VALIDATION_ERROR", "Answer request payload is required.");

        if (!AnswerTextRules.IsAnswerBodyValid(req.Body, req.IsAnonymous, out var validationError))
            throw new AnswerException("VALIDATION_ERROR", validationError);

        var question = await repository.FindQuestionAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue)
            throw new AnswerException("NOT_FOUND", "Question not found.");

        if (question.AreCommentsLocked || question.Status is not ("OPEN" or "RESOLVED"))
            throw new AnswerException("QUESTION_LOCKED", "This question is locked or closed and cannot receive new answers.");

        var sanitizedBody = sanitizer.Sanitize(req.Body);
        if (!sanitizer.HasContent(sanitizedBody) || !AnswerTextRules.HasEnoughReadableText(sanitizedBody))
            throw new AnswerException("INVALID_CONTENT", "Answer body must contain at least 10 characters of readable text after sanitization.");

        var now = Now;
        var answer = new Answer
        {
            QuestionId = request.QuestionId,
            AuthorUserId = request.AuthorUserId,
            Body = sanitizedBody,
            IsAnonymous = false,
            IsModeratorVerified = false,
            VerifiedByStaffId = null,
            VerifiedAt = null,
            Status = "PUBLISHED",
            CreatedAt = now,
            UpdatedAt = now
        };

        repository.AddAnswer(answer);
        await repository.SaveAnswerAsync(answer, ct);

        return MapAnswer(answer);
    }

    // ─── Update Expert Answer ────────────────────────────────────────────────

    public async Task<AnswerDetailDto> Handle(UpdateExpertAnswerCommand request, CancellationToken ct)
    {
        if (request.RequestingUserId <= 0 || request.QuestionId <= 0 || request.AnswerId <= 0)
            throw new AnswerException("VALIDATION_ERROR", "RequestingUserId, QuestionId, and AnswerId must be positive integers.");

        var req = request.Request ?? throw new AnswerException("VALIDATION_ERROR", "Answer update payload is required.");

        if (!AnswerTextRules.IsAnswerBodyValid(req.Body, req.IsAnonymous, out var validationError))
            throw new AnswerException("VALIDATION_ERROR", validationError);

        var question = await repository.FindQuestionAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue)
            throw new AnswerException("NOT_FOUND", "Question not found.");

        if (question.AreCommentsLocked || question.Status is not ("OPEN" or "RESOLVED"))
            throw new AnswerException("QUESTION_LOCKED", "This question is locked or closed and its answers cannot be modified.");

        var answer = await repository.FindAnswerAsync(request.AnswerId, ct);
        if (answer is null || answer.DeletedAt.HasValue || answer.QuestionId != request.QuestionId)
            throw new AnswerException("NOT_FOUND", "Answer not found.");

        if (answer.AuthorUserId != request.RequestingUserId)
            throw new AnswerException("FORBIDDEN", "Only the author can update this answer.");

        if (answer.Status != "PUBLISHED")
            throw new AnswerException("INVALID_STATE", "This answer cannot be edited in its current moderation state.");

        var sanitizedBody = sanitizer.Sanitize(req.Body);
        if (!sanitizer.HasContent(sanitizedBody) || !AnswerTextRules.HasEnoughReadableText(sanitizedBody))
            throw new AnswerException("INVALID_CONTENT", "Answer body must contain at least 10 characters of readable text after sanitization.");

        answer.Body = sanitizedBody;
        answer.IsAnonymous = false;
        // Editing a verified answer invalidates prior moderator verification until re-reviewed
        answer.IsModeratorVerified = false;
        answer.VerifiedByStaffId = null;
        answer.VerifiedAt = null;
        answer.UpdatedAt = Now;

        await repository.SaveAnswerAsync(answer, ct);

        return MapAnswer(answer);
    }

    // ─── Delete Expert Answer ────────────────────────────────────────────────

    public async Task Handle(DeleteExpertAnswerCommand request, CancellationToken ct)
    {
        if (request.RequestingUserId <= 0 || request.QuestionId <= 0 || request.AnswerId <= 0)
            throw new AnswerException("VALIDATION_ERROR", "RequestingUserId, QuestionId, and AnswerId must be positive integers.");

        var answer = await repository.FindAnswerAsync(request.AnswerId, ct);
        if (answer is null || answer.DeletedAt.HasValue || answer.QuestionId != request.QuestionId)
            throw new AnswerException("NOT_FOUND", "Answer not found.");

        if (answer.AuthorUserId != request.RequestingUserId)
            throw new AnswerException("FORBIDDEN", "Only the author can delete this answer.");

        answer.DeletedAt = Now;
        answer.UpdatedAt = Now;

        await repository.SaveAnswerAsync(answer, ct);
    }

    // ─── Create Question (Q&A support) ───────────────────────────────────────

    public async Task<QuestionDetailDto> Handle(CreateQuestionCommand request, CancellationToken ct)
    {
        if (request.AuthorUserId <= 0)
            throw new AnswerException("VALIDATION_ERROR", "AuthorUserId must be a positive integer.");

        var req = request.Request ?? throw new AnswerException("VALIDATION_ERROR", "Question request payload is required.");

        if (!AnswerTextRules.IsQuestionTitleValid(req.Title, out var titleError))
            throw new AnswerException("VALIDATION_ERROR", titleError);

        if (!AnswerTextRules.IsAnswerBodyValid(req.Body, isAnonymous: false, out var bodyError))
            throw new AnswerException("VALIDATION_ERROR", bodyError);

        if (req.CourseId.HasValue && req.CourseId.Value <= 0)
            throw new AnswerException("VALIDATION_ERROR", "CourseId must be a positive integer.");

        var tagIds = req.SemanticTagIds ?? [];
        if (tagIds.Length > AnswerTextRules.MaxSemanticTagsCount || tagIds.Any(id => id <= 0) || tagIds.Distinct().Count() != tagIds.Length)
            throw new AnswerException("VALIDATION_ERROR", "Provide at most 10 distinct positive SemanticTagIds.");

        var sanitizedBody = sanitizer.Sanitize(req.Body);
        if (!sanitizer.HasContent(sanitizedBody) || !AnswerTextRules.HasEnoughReadableText(sanitizedBody))
            throw new AnswerException("INVALID_CONTENT", "Question body must contain at least 10 characters of readable text.");

        var now = Now;
        var question = new Question
        {
            AuthorUserId = request.AuthorUserId,
            CourseId = req.CourseId,
            Title = AnswerTextRules.NormalizeSingleLine(req.Title),
            Body = sanitizedBody,
            IsAnonymous = req.IsAnonymous,
            IsPinned = false,
            AreCommentsLocked = false,
            Status = "OPEN",
            ViewCount = 0,
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var id in tagIds)
        {
            question.ContentTags.Add(new ContentTag
            {
                SemanticTagId = id,
                AssignedByUserId = request.AuthorUserId,
                AssignedAt = now
            });
        }

        repository.AddQuestion(question);
        await repository.SaveQuestionAsync(question, ct);

        return MapQuestion(question);
    }

    internal static AnswerDetailDto MapAnswer(Answer a) => new(
        a.AnswerId,
        a.QuestionId,
        a.AuthorUserId,
        a.Body,
        a.IsAnonymous,
        a.IsModeratorVerified,
        a.VerifiedByStaffId,
        a.VerifiedAt,
        a.Status,
        a.CreatedAt,
        a.UpdatedAt);

    internal static QuestionDetailDto MapQuestion(Question q) => new(
        q.QuestionId,
        q.AuthorUserId,
        q.CourseId,
        q.BestAnswerId,
        q.Title,
        q.Body,
        q.IsAnonymous,
        q.IsPinned,
        q.AreCommentsLocked,
        q.Status,
        q.ViewCount,
        q.ResolvedAt,
        q.CreatedAt,
        q.UpdatedAt,
        q.ContentTags.Select(t => t.SemanticTagId).Order().ToArray());
}

