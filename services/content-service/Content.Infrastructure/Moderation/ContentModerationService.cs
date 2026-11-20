using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Content.Application.DTOs.Moderation;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using Content.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Content.Infrastructure.Moderation;

public sealed class ContentModerationService : IContentModerationService
{
    private static DateTime NowUnspecified => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    private readonly ContentDbContext _db;
    private readonly IDeepSeekModerationService _deepSeekService;
    private readonly INotificationDispatcher _notifier;
    private readonly ILogger<ContentModerationService> _logger;
    private readonly IFileStorageService? _fileStorage;

    public ContentModerationService(
        ContentDbContext db,
        IDeepSeekModerationService deepSeekService,
        INotificationDispatcher notifier,
        ILogger<ContentModerationService> logger,
        IFileStorageService? fileStorage = null)
    {
        _db = db;
        _deepSeekService = deepSeekService;
        _notifier = notifier;
        _logger = logger;
        _fileStorage = fileStorage;
    }

    public async Task<ContentScanResult> ScanAndModerateAsync(ContentScanRequest request, CancellationToken ct = default)
    {
        // Check image filename or URL for sensitive keywords
        if (!string.IsNullOrWhiteSpace(request.ImageUrl))
        {
            var fileNameCheck = FastHeuristicScanner.ScanFileName(request.ImageUrl);
            if (fileNameCheck.IsFlagged)
            {
                var severeScanResult = new ContentScanResult(
                    IsViolation: true,
                    Severity: "SEVERE",
                    Confidence: 1.0,
                    Action: "AUTO_REJECT",
                    ViolationReason: fileNameCheck.Reason,
                    Categories: new List<string> { "SEXUAL_CONTENT" },
                    FastScanMatch: request.ImageUrl
                );

                await EnforceModerationDecisionAsync(request, severeScanResult, ct);
                return severeScanResult;
            }
        }

        // Deep inspect image stream for NSFW / Skin tone (>= 70% auto-reject, 25-70% quarantine)
        string? targetImageKey = null;
        if (!string.IsNullOrWhiteSpace(request.ImageUrl))
        {
            targetImageKey = StorageUrlHelper.ExtractStorageKey(request.ImageUrl);
        }
        if (string.IsNullOrWhiteSpace(targetImageKey) && !string.IsNullOrWhiteSpace(request.Content))
        {
            var keys = StorageUrlHelper.ExtractStorageKeysFromMarkdown(request.Content);
            if (keys.Count > 0)
            {
                targetImageKey = keys[0];
            }
        }

        if (_fileStorage != null && !string.IsNullOrWhiteSpace(targetImageKey))
        {
            try
            {
                if (await _fileStorage.ExistsAsync(targetImageKey, ct))
                {
                    await using var rawStream = await _fileStorage.OpenReadStreamAsync(targetImageKey, ct);
                    await using var memoryStream = new MemoryStream();
                    await rawStream.CopyToAsync(memoryStream, ct);
                    memoryStream.Position = 0;

                    var (isNsfw, skinRatio, nsfwReason) = FastHeuristicScanner.DetectNsfwSkinTone(memoryStream);
                    if (isNsfw)
                    {
                        if (skinRatio >= 0.60)
                        {
                            var severeScanResult = new ContentScanResult(
                                IsViolation: true,
                                Severity: "SEVERE",
                                Confidence: 1.0,
                                Action: "AUTO_REJECT",
                                ViolationReason: "Hình ảnh tải lên vi phạm nghiêm trọng Tiêu chuẩn cộng đồng (chứa nội dung mang tính chất 18+, khiêu dâm hoặc khỏa thân). Bài viết bị từ chối tự động và hình ảnh đã bị gỡ bỏ.",
                                Categories: new List<string> { "SEXUAL_CONTENT" },
                                FastScanMatch: "NSFW_IMAGE_SEVERE"
                            );
                            await EnforceModerationDecisionAsync(request, severeScanResult, ct);
                            return severeScanResult;
                        }
                        else if (skinRatio >= 0.12)
                        {
                            var quarantineScanResult = new ContentScanResult(
                                IsViolation: true,
                                Severity: "SUSPICIOUS",
                                Confidence: Math.Round(skinRatio, 2),
                                Action: "QUARANTINE_SUSPICIOUS",
                                ViolationReason: "Hình ảnh chứa nội dung nhạy cảm hoặc hở hang, không phù hợp với Tiêu chuẩn cộng đồng. Bài viết được tạm giữ 3 ngày và ẩn khỏi toàn bộ trang web để bạn có thể gửi giải trình kháng cáo.",
                                Categories: new List<string> { "SEXUAL_CONTENT" },
                                FastScanMatch: "NSFW_IMAGE_SUSPICIOUS"
                            );
                            await EnforceModerationDecisionAsync(request, quarantineScanResult, ct);
                            return quarantineScanResult;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to inspect image stream for key {Key}", targetImageKey);
            }
        }

        // 1. Stage 1: Fast Heuristic Server-side Scan (< 10ms)
        var fastResult = FastHeuristicScanner.ScanText(request.Title, request.Content);

        // If Fast Scan is completely clean, let it publish immediately
        if (!fastResult.IsFlagged)
        {
            return new ContentScanResult(
                IsViolation: false,
                Severity: "CLEAN",
                Confidence: 1.0,
                Action: "APPROVE",
                ViolationReason: null,
                Categories: new List<string>(),
                FastScanMatch: null
            );
        }

        // If Fast Scan detected severe violation (18+, severe profanity, illegal), enforce AUTO_REJECT immediately!
        if (fastResult.IsSevere)
        {
            _logger.LogWarning("Fast scan detected SEVERE violation '{Pattern}' in '{Title}'. Immediate AUTO_REJECT applied.",
                fastResult.MatchedPattern, request.Title);

            var severeScanResult = new ContentScanResult(
                IsViolation: true,
                Severity: "SEVERE",
                Confidence: 1.0,
                Action: "AUTO_REJECT",
                ViolationReason: fastResult.Reason,
                Categories: new List<string> { fastResult.Category },
                FastScanMatch: fastResult.MatchedPattern
            );

            await EnforceModerationDecisionAsync(request, severeScanResult, ct);
            return severeScanResult;
        }

        _logger.LogInformation("Fast scan flagged content '{Title}'. Pattern: {Pattern}. Calling DeepSeek AI for deep analysis...",
            request.Title, fastResult.MatchedPattern);

        // 2. Stage 2: DeepSeek AI Moderation Scan (~400-800ms)
        var aiResult = await _deepSeekService.AnalyzeContentAsync(
            request.Title,
            request.Content,
            $"Hệ thống quét nhanh phát hiện từ: '{fastResult.MatchedPattern}' ({fastResult.Reason})",
            ct);

        var finalSeverity = aiResult.Severity;
        var finalAction = aiResult.Action;
        var reason = !string.IsNullOrWhiteSpace(aiResult.ReasonVi) ? aiResult.ReasonVi : fastResult.Reason;

        // Strict enforcement: if AI indicates severe violation or toxic/sexual/harassment/violence, AUTO_REJECT!
        if (aiResult.IsViolation && (aiResult.Severity == "SEVERE" || aiResult.Categories.Any(c => c is "toxic" or "sexual" or "harassment" or "violence") || aiResult.Confidence >= 0.5))
        {
            finalSeverity = "SEVERE";
            finalAction = "AUTO_REJECT";
        }
        else if (aiResult.IsViolation || fastResult.IsFlagged)
        {
            finalSeverity = "SUSPICIOUS";
            finalAction = "QUEUE_MODERATION";
        }

        var scanResult = new ContentScanResult(
            IsViolation: aiResult.IsViolation || fastResult.IsFlagged,
            Severity: finalSeverity,
            Confidence: aiResult.Confidence > 0 ? aiResult.Confidence : 0.9,
            Action: finalAction,
            ViolationReason: reason,
            Categories: aiResult.Categories.Count > 0 ? aiResult.Categories : new List<string> { fastResult.Category },
            FastScanMatch: fastResult.MatchedPattern
        );

        // 3. Persist Moderation Record and enforce Quarantine / Review
        await EnforceModerationDecisionAsync(request, scanResult, ct);

        return scanResult;
    }

    private async Task EnforceModerationDecisionAsync(ContentScanRequest req, ContentScanResult result, CancellationToken ct)
    {
        var record = await _db.ContentModerations
            .FirstOrDefaultAsync(m => m.TargetType == req.TargetType && m.TargetId == req.TargetId, ct);

        if (record == null)
        {
            record = new ContentModeration
            {
                TargetType = req.TargetType,
                TargetId = req.TargetId,
                AuthorUserId = req.AuthorUserId,
                TargetTitle = req.Title.Length > 250 ? req.Title[..250] : req.Title,
                TargetContentExcerpt = req.Content.Length > 2000 ? req.Content[..2000] : req.Content,
                CreatedAt = NowUnspecified
            };
            _db.ContentModerations.Add(record);
        }

        record.Severity = result.Severity;
        record.Confidence = result.Confidence;
        record.Categories = string.Join(",", result.Categories);
        record.ViolationReason = result.ViolationReason;
        record.FastScanMatch = result.FastScanMatch;
        record.UpdatedAt = NowUnspecified;

        if (result.Action == "AUTO_REJECT" || result.Severity == "SEVERE")
        {
            record.Status = "REJECTED_QUARANTINED";
            record.RejectCount = Math.Max(record.RejectCount, 1);
            record.QuarantinedAt = NowUnspecified;
            record.CanAppealUntil = NowUnspecified.AddDays(3); // 3-day quarantine window

            // Auto-purge any violating images from Cloudflare R2 storage immediately!
            if (_fileStorage != null)
            {
                if (!string.IsNullOrWhiteSpace(req.ImageUrl))
                {
                    var coverKey = StorageUrlHelper.ExtractStorageKey(req.ImageUrl);
                    if (!string.IsNullOrWhiteSpace(coverKey))
                    {
                        try { await _fileStorage.DeleteFileAsync(coverKey, ct); } catch {}
                    }
                }

                var embeddedKeys = StorageUrlHelper.ExtractStorageKeysFromMarkdown(req.Content);
                foreach (var key in embeddedKeys)
                {
                    try { await _fileStorage.DeleteFileAsync(key, ct); } catch {}
                }
            }

            // Update content status to prevent public display
            await UpdateContentStatusAsync(req.TargetType, req.TargetId, "REJECTED", ct);

            // Send notification ONLY to author (Operators will only receive alert when author submits an appeal)
            await _notifier.SendNotificationAsync(
                recipientUserId: req.AuthorUserId,
                type: "CONTENT_REJECTED",
                title: "Nội dung bài viết tạm giữ do vi phạm Tiêu chuẩn cộng đồng",
                message: $"Bài viết '{req.Title}' của bạn đã bị tạm giữ và ẩn khỏi toàn bộ trang web do: {result.ViolationReason}. Bạn có 3 ngày kể từ bây giờ để xem chi tiết thông báo và gửi kháng cáo giải trình đến Ban quản trị.",
                actionUrl: "/notifications",
                targetType: req.TargetType,
                targetId: req.TargetId,
                ct: ct);
        }
        else if (result.Action == "QUARANTINE_SUSPICIOUS" || result.Action == "QUEUE_MODERATION" || result.Severity == "SUSPICIOUS")
        {
            record.Status = "REJECTED_QUARANTINED";
            record.QuarantinedAt = NowUnspecified;
            record.CanAppealUntil = NowUnspecified.AddDays(3);

            // Update content status in DB to REJECTED so it is completely hidden from the entire website
            await UpdateContentStatusAsync(req.TargetType, req.TargetId, "REJECTED", ct);

            // Send notification to author with 3-day appeal instruction
            await _notifier.SendNotificationAsync(
                recipientUserId: req.AuthorUserId,
                type: "CONTENT_REJECTED",
                title: "Nội dung bài viết tạm giữ do nghi vấn vi phạm",
                message: $"Bài viết '{req.Title}' của bạn đã bị tạm giữ và ẩn khỏi toàn bộ trang web do: {result.ViolationReason}. Bạn có 3 ngày kể từ bây giờ để xem chi tiết thông báo và gửi kháng cáo giải trình đến Ban quản trị.",
                actionUrl: "/notifications",
                targetType: req.TargetType,
                targetId: req.TargetId,
                ct: ct);
        }
        else
        {
            record.Status = "APPROVED";
            await UpdateContentStatusAsync(req.TargetType, req.TargetId, "PUBLISHED", ct);
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> SubmitAppealAsync(long userId, SubmitAppealRequest request, CancellationToken ct = default)
    {
        var record = await _db.ContentModerations
            .FirstOrDefaultAsync(m => m.TargetType == request.TargetType && m.TargetId == request.TargetId, ct);

        if (record == null)
            throw new ArticleException("NOT_FOUND", "Không tìm thấy thông tin kiểm duyệt của bài viết.");

        if (record.AuthorUserId != userId)
            throw new ArticleException("FORBIDDEN", "Chỉ tác giả mới có quyền gửi kháng cáo bài viết này.");

        if (record.RejectCount >= 3)
            throw new ArticleException("MAX_REJECTIONS_EXCEEDED", "Bài viết đã bị từ chối 3 lần và không thể kháng cáo thêm.");

        if (record.CanAppealUntil.HasValue && DateTime.UtcNow > record.CanAppealUntil.Value)
            throw new ArticleException("APPEAL_WINDOW_EXPIRED", "Thời hạn 3 ngày kháng cáo cho bài viết này đã kết thúc.");

        record.Status = "APPEAL_PENDING";
        record.AppealReason = request.AppealReason.Trim();
        record.AppealedAt = NowUnspecified;
        record.ReviewedAt = null;
        record.ReviewedByStaffId = null;
        record.ReviewerDecision = null;
        record.ReviewerNote = null;
        record.UpdatedAt = NowUnspecified;

        await _db.SaveChangesAsync(ct);

        // Notify user that appeal has been submitted
        await _notifier.SendNotificationAsync(
            recipientUserId: userId,
            type: "APPEAL_SUBMITTED",
            title: "Kháng cáo đã được tiếp nhận",
            message: $"Yêu cầu kháng cáo cho bài viết '{record.TargetTitle}' đã được gửi tới Ban quản trị để xem xét.",
            actionUrl: "/profile?tab=quarantine",
            targetType: record.TargetType,
            targetId: record.TargetId,
            ct: ct);

        // Notify Operators / Moderators about new appeal to review at https://ops.fhub.com.vn/moderation
        await NotifyOperatorsAsync(
            type: "MODERATION_APPEAL",
            title: "Yêu cầu kháng cáo bài viết mới từ người dùng",
            message: $"Người dùng #{userId} đã gửi kháng cáo cho bài viết '{record.TargetTitle}'. Lý do kháng cáo: '{request.AppealReason}'. Vui lòng kiểm tra và xử lý tại https://ops.fhub.com.vn/moderation.",
            actionUrl: "/moderator",
            targetType: record.TargetType,
            targetId: record.TargetId,
            ct: ct);

        return true;
    }

    public async Task<List<QuarantinedItemDto>> GetUserQuarantinedItemsAsync(long userId, CancellationToken ct = default)
    {
        var items = await _db.ContentModerations
            .AsNoTracking()
            .Where(m => m.AuthorUserId == userId &&
                        (m.Status == "REJECTED_QUARANTINED" || m.Status == "APPEAL_PENDING" || m.Status == "PENDING_REVIEW"))
            .OrderByDescending(m => m.UpdatedAt)
            .ToListAsync(ct);

        var now = NowUnspecified;
        return items.Select(m =>
        {
            var remainingHours = m.CanAppealUntil.HasValue
                ? Math.Max(0, (m.CanAppealUntil.Value - now).TotalHours)
                : 0;

            return new QuarantinedItemDto(
                m.ContentModerationId,
                m.TargetType,
                m.TargetId,
                m.AuthorUserId,
                m.TargetTitle,
                m.TargetContentExcerpt,
                m.Status,
                m.Severity,
                m.ViolationReason,
                m.RejectCount,
                m.QuarantinedAt,
                m.CanAppealUntil,
                Math.Round(remainingHours, 1),
                m.AppealReason,
                m.AppealedAt,
                m.CreatedAt
            );
        }).ToList();
    }

    public async Task<List<ModerationQueueItemDto>> GetModerationQueueAsync(string? statusFilter = null, CancellationToken ct = default)
    {
        var query = _db.ContentModerations.AsNoTracking().AsQueryable();

        if (string.Equals(statusFilter, "PROCESSED", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(statusFilter, "HISTORY", StringComparison.OrdinalIgnoreCase))
        {
            // History tab: All items reviewed by staff or with final terminal status
            query = query.Where(m => m.ReviewedAt != null || m.Status == "APPROVED" || m.Status == "DELETED_PERMANENT");
        }
        else if (string.Equals(statusFilter, "PENDING_REVIEW", StringComparison.OrdinalIgnoreCase))
        {
            // AI suspicious queue: Pending review and not yet reviewed
            query = query.Where(m => m.Status == "PENDING_REVIEW" && m.ReviewedAt == null);
        }
        else if (string.Equals(statusFilter, "APPEAL_PENDING", StringComparison.OrdinalIgnoreCase))
        {
            // Pending appeal review by operator
            query = query.Where(m => m.Status == "APPEAL_PENDING" && m.ReviewedAt == null);
        }
        else if (string.Equals(statusFilter, "REJECTED_QUARANTINED", StringComparison.OrdinalIgnoreCase))
        {
            // Initial auto-rejected items currently in 3-day quarantine waiting for appeal (not yet reviewed by operator)
            query = query.Where(m => m.Status == "REJECTED_QUARANTINED" && m.ReviewedAt == null);
        }
        else if (!string.IsNullOrWhiteSpace(statusFilter) && !string.Equals(statusFilter, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(m => m.Status == statusFilter);
        }
        else
        {
            // Default active queue: Only items waiting for operator action (user appealed or AI flagged)
            query = query.Where(m => m.ReviewedAt == null &&
                                     (m.Status == "PENDING_REVIEW" || m.Status == "APPEAL_PENDING" || m.Status == "REJECTED_QUARANTINED"));
        }

        var items = await query
            .OrderByDescending(m => m.ReviewedAt ?? m.AppealedAt ?? m.UpdatedAt)
            .Take(100)
            .ToListAsync(ct);

        return items.Select(m => new ModerationQueueItemDto(
            m.ContentModerationId,
            m.TargetType,
            m.TargetId,
            m.AuthorUserId,
            m.TargetTitle,
            m.TargetContentExcerpt,
            m.Status,
            m.Severity,
            m.Confidence,
            m.ViolationReason,
            m.Categories,
            m.RejectCount,
            m.AppealReason,
            m.AppealedAt,
            m.CanAppealUntil,
            m.CreatedAt,
            m.ReviewedAt,
            m.ReviewedByStaffId,
            m.ReviewerDecision,
            m.ReviewerNote
        )).ToList();
    }

    public async Task<bool> ProcessOperatorDecisionAsync(long staffId, OperatorDecisionRequest request, CancellationToken ct = default)
    {
        var record = await _db.ContentModerations
            .FirstOrDefaultAsync(m => m.ContentModerationId == request.ContentModerationId, ct);

        if (record == null)
            throw new ArticleException("NOT_FOUND", "Không tìm thấy hồ sơ kiểm duyệt.");

        var isApprove = string.Equals(request.Decision, "APPROVE", StringComparison.OrdinalIgnoreCase);

        record.ReviewedByStaffId = staffId;
        record.ReviewedAt = NowUnspecified;
        record.ReviewerDecision = isApprove ? "APPROVED" : "REJECTED";
        record.ReviewerNote = request.ReviewerNote?.Trim();
        record.UpdatedAt = NowUnspecified;

        if (isApprove)
        {
            record.Status = "APPROVED";
            await UpdateContentStatusAsync(record.TargetType, record.TargetId, "PUBLISHED", ct);

            // Notify user of approval
            await _notifier.SendNotificationAsync(
                recipientUserId: record.AuthorUserId,
                type: "APPEAL_APPROVED",
                title: "Kháng cáo bài viết đã được chấp thuận",
                message: $"Kháng cáo cho bài viết '{record.TargetTitle}' đã được Ban quản trị phê duyệt. Bài viết đã được khôi phục công khai!",
                actionUrl: record.TargetType == "QUESTION" ? $"/questions/{record.TargetId}" : $"/articles/{record.TargetId}",
                targetType: record.TargetType,
                targetId: record.TargetId,
                ct: ct);
        }
        else
        {
            record.RejectCount++;

            if (record.RejectCount >= 3)
            {
                record.Status = "DELETED_PERMANENT";
                await SoftDeleteContentAsync(record.TargetType, record.TargetId, ct);

                // Auto-purge all associated media from R2 on 3rd permanent rejection
                if (_fileStorage != null)
                {
                    var markdownKeys = StorageUrlHelper.ExtractStorageKeysFromMarkdown(record.TargetContentExcerpt ?? "");
                    foreach (var key in markdownKeys)
                    {
                        try { await _fileStorage.DeleteFileAsync(key, ct); } catch {}
                    }
                }

                // Notify user of 3rd rejection and permanent deletion
                await _notifier.SendNotificationAsync(
                    recipientUserId: record.AuthorUserId,
                    type: "CONTENT_DELETED_PERMANENT",
                    title: "Bài viết đã bị xóa vĩnh viễn",
                    message: $"Bài viết '{record.TargetTitle}' đã bị từ chối 3 lần và đã bị xóa vĩnh viễn khỏi nền tảng do không đáp ứng tiêu chuẩn cộng đồng.",
                    targetType: record.TargetType,
                    targetId: record.TargetId,
                    ct: ct);
            }
            else
            {
                record.Status = "REJECTED_QUARANTINED";
                record.CanAppealUntil = NowUnspecified.AddDays(3); // Reset 3 days for next appeal round

                // CRUCIAL: Set target content status in database to REJECTED so it never leaks onto public feed
                await UpdateContentStatusAsync(record.TargetType, record.TargetId, "REJECTED", ct);

                // Notify user of rejection with remaining attempts
                await _notifier.SendNotificationAsync(
                    recipientUserId: record.AuthorUserId,
                    type: "APPEAL_REJECTED",
                    title: "Kháng cáo bài viết bị từ chối",
                    message: $"Kháng cáo cho bài viết '{record.TargetTitle}' đã bị từ chối (Lần {record.RejectCount}/3). Bạn có thể gửi lại kháng cáo trong vòng 3 ngày tới.",
                    actionUrl: "/profile?tab=quarantine",
                    targetType: record.TargetType,
                    targetId: record.TargetId,
                    ct: ct);
            }
        }

        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<int> PurgeExpiredQuarantinedItemsAsync(CancellationToken ct = default)
    {
        var now = NowUnspecified;
        var expiredItems = await _db.ContentModerations
            .Where(m => m.Status == "REJECTED_QUARANTINED" && m.CanAppealUntil.HasValue && m.CanAppealUntil.Value < now)
            .Take(100)
            .ToListAsync(ct);

        if (expiredItems.Count == 0) return 0;

        foreach (var item in expiredItems)
        {
            item.Status = "DELETED_PERMANENT";
            item.UpdatedAt = now;
            await SoftDeleteContentAsync(item.TargetType, item.TargetId, ct);
        }

        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Purged {Count} expired quarantined items.", expiredItems.Count);
        return expiredItems.Count;
    }

    private async Task UpdateContentStatusAsync(string targetType, long targetId, string status, CancellationToken ct)
    {
        if (targetType == "ARTICLE")
        {
            var article = await _db.Articles.FirstOrDefaultAsync(a => a.ArticleId == targetId, ct);
            if (article != null)
            {
                article.Status = status;
                if (status == "PUBLISHED")
                {
                    article.PublishedAt ??= NowUnspecified;
                    article.DeletedAt = null;
                }
                article.UpdatedAt = NowUnspecified;
            }
        }
        else if (targetType == "QUESTION")
        {
            var question = await _db.Questions.FirstOrDefaultAsync(q => q.QuestionId == targetId, ct);
            if (question != null)
            {
                question.Status = status == "PUBLISHED" ? "OPEN" : status;
                if (status == "PUBLISHED") question.DeletedAt = null;
                question.UpdatedAt = NowUnspecified;
            }
        }
    }

    private async Task NotifyOperatorsAsync(string type, string title, string message, string actionUrl, string targetType, long targetId, CancellationToken ct)
    {
        // Operator notifications must only go to administrative/moderator accounts, NEVER regular student accounts!
        long[] operatorUserIds = [1];
        foreach (var opId in operatorUserIds)
        {
            try
            {
                await _notifier.SendNotificationAsync(
                    recipientUserId: opId,
                    type: type,
                    title: title,
                    message: message,
                    actionUrl: actionUrl,
                    targetType: targetType,
                    targetId: targetId,
                    ct: ct);
            }
            catch {}
        }
    }

    private async Task SoftDeleteContentAsync(string targetType, long targetId, CancellationToken ct)
    {
        var now = NowUnspecified;
        if (targetType == "ARTICLE")
        {
            var article = await _db.Articles.FirstOrDefaultAsync(a => a.ArticleId == targetId, ct);
            if (article != null)
            {
                article.DeletedAt = now;
                article.Status = "DELETED";
                article.UpdatedAt = now;
            }
        }
        else if (targetType == "QUESTION")
        {
            var question = await _db.Questions.FirstOrDefaultAsync(q => q.QuestionId == targetId, ct);
            if (question != null)
            {
                question.DeletedAt = now;
                question.Status = "DELETED";
                question.UpdatedAt = now;
            }
        }
    }
}
