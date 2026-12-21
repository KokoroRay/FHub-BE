using Content.Application.DTOs.Questions;
using Content.Application.Interfaces;
using Content.Application.Services;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using Content.Application.DTOs.Moderation;
using MediatR;

namespace Content.Application.Features.Commands.Questions;

// Xử lý các lệnh tạo, cập nhật và xóa mềm câu hỏi (bao gồm kiểm duyệt AI, đồng bộ thẻ và dọn ảnh Markdown).
public sealed class QuestionCommandHandlers(
    IQuestionRepository repository,
    TimeProvider clock,
    IContentModerationService? moderationService = null,
    IFileStorageService? fileStorage = null) :
    IRequestHandler<CreateQuestionCommand, QuestionDetailDto>,
    IRequestHandler<UpdateQuestionCommand, QuestionDetailDto>,
    IRequestHandler<DeleteQuestionCommand>
{
    private DateTime Now => DateTime.SpecifyKind(clock.GetUtcNow().UtcDateTime, DateTimeKind.Unspecified);

    // Tạo câu hỏi mới, gắn thẻ và chạy kiểm duyệt AI trước khi mở công khai (OPEN).
    public async Task<QuestionDetailDto> Handle(CreateQuestionCommand request, CancellationToken ct)
    {
        var trimmedTitle = request.Request.Title.Trim();
        var trimmedBody = request.Request.Body.Trim();

        // Lưu câu hỏi ở trạng thái chờ duyệt ban đầu cùng danh sách thẻ ngữ nghĩa
        var question = new Question
        {
            AuthorUserId = request.UserId,
            Title = trimmedTitle,
            Body = trimmedBody,
            CourseId = request.Request.CourseId,
            IsAnonymous = request.Request.IsAnonymous,
            IsPinned = false,
            AreCommentsLocked = false,
            Status = "PENDING_REVIEW",
            ViewCount = 0,
            CreatedAt = Now,
            UpdatedAt = Now
        };

        ApplyTags(question, request.Request.SemanticTagIds, request.UserId);
        repository.AddQuestion(question);
        await repository.SaveQuestionAsync(question, ct);

        // Quét kiểm duyệt tự động (kèm ảnh đầu tiên trong Markdown nếu có)
        if (moderationService != null)
        {
            string? firstImageUrl = null;
            var imgMatch = System.Text.RegularExpressions.Regex.Match(question.Body, @"!\[.*?\]\(([^\s\)]+)\)");
            if (imgMatch.Success)
            {
                firstImageUrl = imgMatch.Groups[1].Value;
            }

            var scan = await moderationService.ScanAndModerateAsync(new ContentScanRequest(
                TargetType: "QUESTION",
                TargetId: question.QuestionId,
                AuthorUserId: request.UserId,
                Title: question.Title,
                Content: question.Body,
                ImageUrl: firstImageUrl
            ), ct);

            // Xử lý kết quả kiểm duyệt: từ chối & xóa ảnh nếu vi phạm nặng, chờ duyệt hoặc mở công khai
            if (scan.Action == "AUTO_REJECT")
            {
                question.Status = "REJECTED";
                question.DeletedAt = Now;
                if (fileStorage != null)
                {
                    var keys = StorageUrlHelper.ExtractStorageKeysFromMarkdown(question.Body);
                    foreach (var key in keys)
                    {
                        try { await fileStorage.DeleteFileAsync(key, ct); } catch {}
                    }
                }
                await repository.SaveQuestionAsync(question, ct);
                throw new QuestionException("CONTENT_MODERATION_REJECTED", $"{scan.ViolationReason}. Vui lòng gỡ liên kết hoặc chỉnh sửa lại nội dung.");
            }
            else if (scan.Action == "QUARANTINE_SUSPICIOUS")
            {
                question.Status = "REJECTED";
                await repository.SaveQuestionAsync(question, ct);
            }
            else if (scan.Action == "QUEUE_MODERATION" || scan.Severity == "SUSPICIOUS")
            {
                question.Status = "PENDING_REVIEW";
                await repository.SaveQuestionAsync(question, ct);
            }
            else
            {
                question.Status = "OPEN";
                await repository.SaveQuestionAsync(question, ct);
            }
        }
        else
        {
            question.Status = "OPEN";
            await repository.SaveQuestionAsync(question, ct);
        }

        return MapDetail(question, request.UserId, isPrivileged: false);
    }

    // Cập nhật câu hỏi hiện có, đồng bộ thẻ và dọn các ảnh Markdown đã bị gỡ bỏ.
    public async Task<QuestionDetailDto> Handle(UpdateQuestionCommand request, CancellationToken ct)
    {
        // Tìm câu hỏi và kiểm tra quyền sở hữu cũng như trạng thái chưa bị đóng
        var question = await repository.FindQuestionAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue)
        {
            throw new QuestionException("NOT_FOUND", "Question not found.");
        }

        if (question.AuthorUserId != request.UserId && !request.IsPrivileged)
        {
            throw new QuestionException("FORBIDDEN", "Only the author or authorized staff can update this question.");
        }

        if (question.Status == "CLOSED" && !request.IsPrivileged)
        {
            throw new QuestionException("INVALID_STATE", "Closed questions cannot be modified.");
        }

        // Áp dụng các trường thay đổi và đồng bộ thẻ ngữ nghĩa
        if (!string.IsNullOrWhiteSpace(request.Request.Title))
        {
            question.Title = request.Request.Title.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.Request.Body))
        {
            question.Body = request.Request.Body.Trim();
        }

        if (request.Request.CourseId.HasValue)
        {
            question.CourseId = request.Request.CourseId.Value;
        }

        if (request.Request.IsAnonymous.HasValue)
        {
            question.IsAnonymous = request.Request.IsAnonymous.Value;
        }

        if (request.Request.SemanticTagIds != null)
        {
            ApplyTags(question, request.Request.SemanticTagIds, request.UserId);
        }

        var oldBody = question.Body;
        question.UpdatedAt = Now;
        await repository.SaveQuestionAsync(question, ct);

        if (moderationService != null)
        {
            string? firstImageUrl = null;
            var imgMatch = System.Text.RegularExpressions.Regex.Match(question.Body, @"!\[.*?\]\(([^\s\)]+)\)");
            if (imgMatch.Success)
            {
                firstImageUrl = imgMatch.Groups[1].Value;
            }

            var scan = await moderationService.ScanAndModerateAsync(new ContentScanRequest(
                TargetType: "QUESTION",
                TargetId: question.QuestionId,
                AuthorUserId: request.UserId,
                Title: question.Title,
                Content: question.Body,
                ImageUrl: firstImageUrl
            ), ct);

            if (scan.Action == "AUTO_REJECT")
            {
                question.Status = "REJECTED";
                question.DeletedAt = Now;
                await repository.SaveQuestionAsync(question, ct);
                throw new QuestionException("CONTENT_MODERATION_REJECTED", $"{scan.ViolationReason}. Vui lòng gỡ liên kết hoặc chỉnh sửa lại nội dung.");
            }
            else if (scan.Action == "QUARANTINE_SUSPICIOUS")
            {
                question.Status = "REJECTED";
                await repository.SaveQuestionAsync(question, ct);
            }
            else if (scan.Action == "QUEUE_MODERATION" || scan.Severity == "SUSPICIOUS")
            {
                question.Status = "PENDING_REVIEW";
                await repository.SaveQuestionAsync(question, ct);
            }
        }

        // Dọn các ảnh cũ trong Markdown không còn xuất hiện sau khi cập nhật
        if (fileStorage != null && oldBody != question.Body)
        {
            var oldKeys = StorageUrlHelper.ExtractStorageKeysFromMarkdown(oldBody);
            var newKeys = StorageUrlHelper.ExtractStorageKeysFromMarkdown(question.Body);
            foreach (var removedKey in oldKeys.Where(k => !newKeys.Contains(k)))
            {
                try { await fileStorage.DeleteFileAsync(removedKey, ct); } catch {}
            }
        }

        return MapDetail(question, request.UserId, request.IsPrivileged);
    }

    // Xóa mềm câu hỏi và dọn toàn bộ ảnh nhúng trong nội dung Markdown.
    public async Task Handle(DeleteQuestionCommand request, CancellationToken ct)
    {
        var question = await repository.FindQuestionAsync(request.QuestionId, ct);
        if (question is null || question.DeletedAt.HasValue)
        {
            throw new QuestionException("NOT_FOUND", "Question not found.");
        }

        if (question.AuthorUserId != request.UserId && !request.IsPrivileged)
        {
            throw new QuestionException("FORBIDDEN", "Only the author or authorized staff can delete this question.");
        }

        question.DeletedAt = Now;
        question.UpdatedAt = Now;

        await repository.SaveQuestionAsync(question, ct);

        if (fileStorage != null)
        {
            var keys = StorageUrlHelper.ExtractStorageKeysFromMarkdown(question.Body);
            foreach (var key in keys)
            {
                try { await fileStorage.DeleteFileAsync(key, ct); } catch {}
            }
        }
    }

    // Đồng bộ danh sách thẻ ngữ nghĩa gắn với câu hỏi.
    private void ApplyTags(Question question, long[]? tagIds, long userId)
    {
        var ids = tagIds ?? [];
        foreach (var tag in question.ContentTags.Where(t => !ids.Contains(t.SemanticTagId)).ToArray())
        {
            question.ContentTags.Remove(tag);
        }

        foreach (var id in ids.Where(id => question.ContentTags.All(t => t.SemanticTagId != id)))
        {
            question.ContentTags.Add(new ContentTag
            {
                SemanticTagId = id,
                AssignedByUserId = userId,
                AssignedAt = Now
            });
        }
    }

    public static QuestionDetailDto MapDetail(Question q, long? currentUserId = null, bool isPrivileged = false)
    {
        var isAuthor = currentUserId.HasValue && currentUserId.Value == q.AuthorUserId;
        var canViewAuthor = !q.IsAnonymous || isAuthor || isPrivileged;
        var authorId = canViewAuthor ? (long?)q.AuthorUserId : null;
        var authorName = canViewAuthor ? null : "Sinh viên ẩn danh";

        var tagIds = q.ContentTags.Select(t => t.SemanticTagId).Order().ToArray();
        var answerCount = q.Answers.Count(a => a.DeletedAt == null);
        var commentCount = q.Comments.Count(c => c.DeletedAt == null);

        AnswerDto? bestAnswerDto = null;
        if (q.BestAnswer != null && q.BestAnswer.DeletedAt == null)
        {
            var isBestAuthor = currentUserId.HasValue && currentUserId.Value == q.BestAnswer.AuthorUserId;
            var canViewBestAuthor = !q.BestAnswer.IsAnonymous || isBestAuthor || isPrivileged;
            bestAnswerDto = new AnswerDto(
                q.BestAnswer.AnswerId,
                q.BestAnswer.QuestionId,
                canViewBestAuthor ? q.BestAnswer.AuthorUserId : null,
                canViewBestAuthor ? null : "Sinh viên ẩn danh",
                q.BestAnswer.Body,
                q.BestAnswer.IsAnonymous,
                q.BestAnswer.IsModeratorVerified,
                q.BestAnswer.VerifiedByStaffId,
                q.BestAnswer.VerifiedAt,
                q.BestAnswer.Status,
                true,
                q.BestAnswer.CreatedAt,
                q.BestAnswer.UpdatedAt,
                q.BestAnswer.Comments.Count(c => c.DeletedAt == null));
        }

        return new QuestionDetailDto(
            q.QuestionId,
            authorId,
            authorName,
            q.CourseId,
            q.Title,
            q.Body,
            q.IsAnonymous,
            q.IsPinned,
            q.AreCommentsLocked,
            q.Status,
            q.ViewCount,
            answerCount,
            commentCount,
            q.BestAnswerId != null,
            q.BestAnswerId,
            q.ResolvedAt,
            q.CreatedAt,
            q.UpdatedAt,
            tagIds,
            bestAnswerDto);
    }
}
