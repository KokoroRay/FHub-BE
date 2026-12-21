using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Content.Application.DTOs.Moderation;
using Content.Application.Interfaces;
using Content.Application.Services;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using Content.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Content.Infrastructure.Moderation;

// Dịch vụ điều phối quy trình kiểm duyệt nội dung: quét nhanh heuristic -> OpenAI Moderation API (omni-moderation-latest) -> tạm giữ, kháng cáo và xử lý của BQT
public sealed class ContentModerationService : IContentModerationService
{
    // Trả về thời gian UTC dạng Unspecified để khớp kiểu timestamp without time zone của PostgreSQL
    private static DateTime NowUnspecified => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    private readonly ContentDbContext _db;
    private readonly ITextModerationService _textModerationService;
    private readonly INotificationDispatcher _notifier;
    private readonly ILogger<ContentModerationService> _logger;
    private readonly IFileStorageService? _fileStorage;
    private readonly IImageModerationService? _imageModerationService;
    private readonly IBacklinkModerationService? _backlinkService;

    public ContentModerationService(
        ContentDbContext db,
        ITextModerationService textModerationService,
        INotificationDispatcher notifier,
        ILogger<ContentModerationService> logger,
        IFileStorageService? fileStorage = null,
        IImageModerationService? imageModerationService = null,
        IBacklinkModerationService? backlinkService = null)
    {
        _db = db;
        _textModerationService = textModerationService;
        _notifier = notifier;
        _logger = logger;
        _fileStorage = fileStorage;
        _imageModerationService = imageModerationService;
        _backlinkService = backlinkService;
    }

    // Thực hiện quét nội dung (ảnh + văn bản 2 tầng) và áp dụng quyết định kiểm duyệt tương ứng
    public async Task<ContentScanResult> ScanAndModerateAsync(ContentScanRequest request, CancellationToken ct = default)
    {
        // Kiểm tra tên tệp hoặc URL ảnh xem có chứa từ khóa nhạy cảm không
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

        // Kiểm duyệt hình ảnh từ bộ lưu trữ bằng AI (OpenAI omni-moderation-latest, tự fallback heuristic khi AI lỗi/thiếu key)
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
                    var imageBytes = memoryStream.ToArray();

                    if (_imageModerationService != null)
                    {
                        var fileName = Path.GetFileName(targetImageKey);
                        var imageModResult = await _imageModerationService.ModerateImageAsync(
                            imageBytes,
                            contentType: null,
                            fileName: fileName,
                            ct: ct);

                        if (imageModResult.IsFlagged)
                        {
                            var severeScanResult = new ContentScanResult(
                                IsViolation: true,
                                Severity: "SEVERE",
                                Confidence: 1.0,
                                Action: "AUTO_REJECT",
                                ViolationReason: imageModResult.Reason
                                    ?? "Hình ảnh tải lên vi phạm Tiêu chuẩn cộng đồng. Bài viết bị từ chối tự động và hình ảnh đã bị gỡ bỏ.",
                                Categories: new List<string> { imageModResult.ViolationCategory ?? "SEXUAL_CONTENT" },
                                FastScanMatch: imageModResult.Provider
                            );
                            await EnforceModerationDecisionAsync(request, severeScanResult, ct);
                            return severeScanResult;
                        }
                    }
                    else
                    {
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
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to inspect image stream for key {Key}", targetImageKey);
            }
        }

        // 1. Tầng 1: Quét heuristic nhanh phía server (< 10ms)
        var fastResult = FastHeuristicScanner.ScanText(request.Title, request.Content);

        // Nếu phát hiện vi phạm nghiêm trọng (18+, thô tục nặng, phi pháp, backlink độc hại) thì tự động từ chối ngay
        if (fastResult.IsFlagged && fastResult.IsSevere)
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

        // 1b. Tầng 1.5: Quét liên kết (backlink) độc hại bằng PhoBERT qua ai-service
        var externalUrls = FastHeuristicScanner.ExtractExternalUrls(request.Title, request.Content);
        if (_backlinkService != null && externalUrls.Count > 0)
        {
            var backlinkResult = await _backlinkService.ScanBacklinksAsync(request.Title, request.Content, externalUrls, ct);
            if (backlinkResult.IsViolation)
            {
                _logger.LogWarning("AI Backlink Detector flagged {Count} malicious link(s) in '{Title}': {Reason}",
                    backlinkResult.MaliciousCount, request.Title, backlinkResult.ReasonVi);

                var backlinkScanResult = new ContentScanResult(
                    IsViolation: true,
                    Severity: string.IsNullOrWhiteSpace(backlinkResult.Severity) ? "SEVERE" : backlinkResult.Severity,
                    Confidence: backlinkResult.Confidence > 0 ? backlinkResult.Confidence : 0.95,
                    Action: string.IsNullOrWhiteSpace(backlinkResult.Action) ? "AUTO_REJECT" : backlinkResult.Action,
                    ViolationReason: backlinkResult.ReasonVi ?? "Bài viết chứa liên kết (backlink) độc hại.",
                    Categories: backlinkResult.Categories.Count > 0 ? backlinkResult.Categories : new List<string> { "MALICIOUS_BACKLINK" },
                    FastScanMatch: backlinkResult.Results.FirstOrDefault(r => r.IsMalicious)?.Url ?? externalUrls[0]
                );

                await EnforceModerationDecisionAsync(request, backlinkScanResult, ct);
                return backlinkScanResult;
            }
        }

        // Nếu quét nhanh & quét backlink hoàn toàn sạch thì cho phép xuất bản ngay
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

        _logger.LogInformation("Fast scan flagged content '{Title}'. Pattern: {Pattern}. Calling OpenAI Moderation API for deep analysis...",
            request.Title, fastResult.MatchedPattern);

        // 2. Tầng 2: Gọi OpenAI Moderation API (omni-moderation-latest) phân tích ngữ cảnh chuyên sâu
        var aiResult = await _textModerationService.AnalyzeContentAsync(
            request.Title,
            request.Content,
            $"Hệ thống quét nhanh phát hiện từ: '{fastResult.MatchedPattern}' ({fastResult.Reason})",
            ct);

        var finalSeverity = aiResult.Severity;
        var finalAction = aiResult.Action;
        var reason = !string.IsNullOrWhiteSpace(aiResult.ReasonVi) ? aiResult.ReasonVi : fastResult.Reason;

        // Áp dụng ngưỡng chặt: nếu AI xác nhận vi phạm nặng hoặc thuộc nhóm độc hại/18+/quấy rối/bạo lực thì tự động từ chối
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

        // 3. Lưu hồ sơ kiểm duyệt vào database và áp dụng trạng thái tạm giữ / phê duyệt
        await EnforceModerationDecisionAsync(request, scanResult, ct);

        return scanResult;
    }

    // Ghi nhận kết quả kiểm duyệt, cập nhật trạng thái nội dung, xóa ảnh vi phạm và gửi thông báo cho tác giả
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
            record.CanAppealUntil = NowUnspecified.AddDays(3); // Cửa sổ tạm giữ 3 ngày để tác giả gửi kháng cáo

            // Xóa ngay toàn bộ hình ảnh vi phạm khỏi bộ lưu trữ AWS S3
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

            // Chuyển trạng thái nội dung sang REJECTED để ẩn khỏi hiển thị công khai
            await UpdateContentStatusAsync(req.TargetType, req.TargetId, "REJECTED", ct);

            // Chỉ gửi thông báo cho tác giả (BQT chỉ nhận cảnh báo khi tác giả gửi đơn kháng cáo)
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

            // Đặt trạng thái trong DB thành REJECTED để nội dung nghi vấn không hiển thị công khai
            await UpdateContentStatusAsync(req.TargetType, req.TargetId, "REJECTED", ct);

            // Gửi thông báo cho tác giả kèm hướng dẫn kháng cáo trong vòng 3 ngày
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

    // Xử lý yêu cầu kháng cáo của tác giả cho nội dung bị tạm giữ (tối đa 3 lần bị từ chối và trong hạn 3 ngày)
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

        // Gửi thông báo xác nhận đã tiếp nhận kháng cáo cho tác giả
        await _notifier.SendNotificationAsync(
            recipientUserId: userId,
            type: "APPEAL_SUBMITTED",
            title: "Kháng cáo đã được tiếp nhận",
            message: $"Yêu cầu kháng cáo cho bài viết '{record.TargetTitle}' đã được gửi tới Ban quản trị để xem xét.",
            actionUrl: "/profile?tab=quarantine",
            targetType: record.TargetType,
            targetId: record.TargetId,
            ct: ct);

        // Gửi cảnh báo tới Ban quản trị/Moderator để xem xét kháng cáo trên cổng vận hành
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

    // Lấy danh sách các nội dung đang bị tạm giữ hoặc chờ xét duyệt của một người dùng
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

    // Lấy danh sách hàng đợi kiểm duyệt hoặc lịch sử đã xử lý cho Ban quản trị theo bộ lọc trạng thái
    public async Task<List<ModerationQueueItemDto>> GetModerationQueueAsync(string? statusFilter = null, CancellationToken ct = default)
    {
        var query = _db.ContentModerations.AsNoTracking().AsQueryable();

        if (string.Equals(statusFilter, "PROCESSED", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(statusFilter, "HISTORY", StringComparison.OrdinalIgnoreCase))
        {
            // Tab lịch sử: tất cả các mục đã được nhân sự duyệt hoặc đã ở trạng thái cuối
            query = query.Where(m => m.ReviewedAt != null || m.Status == "APPROVED" || m.Status == "DELETED_PERMANENT");
        }
        else if (string.Equals(statusFilter, "PENDING_REVIEW", StringComparison.OrdinalIgnoreCase))
        {
            // Hàng đợi AI gắn cờ nghi vấn chưa qua kiểm duyệt thủ công
            query = query.Where(m => m.Status == "PENDING_REVIEW" && m.ReviewedAt == null);
        }
        else if (string.Equals(statusFilter, "APPEAL_PENDING", StringComparison.OrdinalIgnoreCase))
        {
            // Hàng đợi kháng cáo đang chờ BQT xử lý
            query = query.Where(m => m.Status == "APPEAL_PENDING" && m.ReviewedAt == null);
        }
        else if (string.Equals(statusFilter, "REJECTED_QUARANTINED", StringComparison.OrdinalIgnoreCase))
        {
            // Các mục bị tự động từ chối đang trong thời gian tạm giữ 3 ngày chờ kháng cáo
            query = query.Where(m => m.Status == "REJECTED_QUARANTINED" && m.ReviewedAt == null);
        }
        else if (!string.IsNullOrWhiteSpace(statusFilter) && !string.Equals(statusFilter, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(m => m.Status == statusFilter);
        }
        else
        {
            // Hàng đợi mặc định: chỉ hiển thị các mục chưa xử lý đang chờ BQT xem xét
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

    // Áp dụng quyết định APPROVE (khôi phục) hoặc REJECT (từ chối/xóa vĩnh viễn ở lần thứ 3) của người kiểm duyệt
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

            // Thông báo cho tác giả rằng kháng cáo đã được chấp thuận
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

                // Xóa toàn bộ tệp phương tiện liên quan trên AWS S3 khi bị từ chối vĩnh viễn ở lần thứ 3
                if (_fileStorage != null)
                {
                    var markdownKeys = StorageUrlHelper.ExtractStorageKeysFromMarkdown(record.TargetContentExcerpt ?? "");
                    foreach (var key in markdownKeys)
                    {
                        try { await _fileStorage.DeleteFileAsync(key, ct); } catch {}
                    }
                }

                // Thông báo cho tác giả về việc bài viết bị xóa vĩnh viễn sau 3 lần từ chối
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
                record.CanAppealUntil = NowUnspecified.AddDays(3); // Gia hạn thêm 3 ngày cho lượt kháng cáo tiếp theo

                // Đảm bảo trạng thái nội dung trong DB vẫn là REJECTED để không bị lộ ra nguồn cấp công khai
                await UpdateContentStatusAsync(record.TargetType, record.TargetId, "REJECTED", ct);

                // Thông báo cho tác giả biết kháng cáo bị từ chối kèm số lượt đã dùng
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

    // Dọn dẹp các nội dung tạm giữ đã quá hạn kháng cáo 3 ngày và chuyển sang trạng thái xóa vĩnh viễn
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

    // Đồng bộ trạng thái bài viết hoặc câu hỏi trong database theo kết quả kiểm duyệt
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
        else if (targetType == "STUDY_MATERIAL")
        {
            var material = await _db.StudyMaterials.FirstOrDefaultAsync(m => m.StudyMaterialId == targetId, ct);
            if (material != null)
            {
                material.Status = status;
                if (status == "PUBLISHED") material.DeletedAt = null;
                material.UpdatedAt = NowUnspecified;
            }
        }
    }

    // Gửi thông báo sự kiện kiểm duyệt chỉ tới các tài khoản quản trị/kiểm duyệt viên
    private async Task NotifyOperatorsAsync(string type, string title, string message, string actionUrl, string targetType, long targetId, CancellationToken ct)
    {
        // Thông báo vận hành chỉ gửi cho tài khoản quản trị viên/moderator, tuyệt đối không gửi cho sinh viên thường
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

    // Đánh dấu xóa mềm bài viết hoặc câu hỏi trong database khi bị xóa vĩnh viễn khỏi kiểm duyệt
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
        else if (targetType == "STUDY_MATERIAL")
        {
            var material = await _db.StudyMaterials.FirstOrDefaultAsync(m => m.StudyMaterialId == targetId, ct);
            if (material != null)
            {
                material.DeletedAt = now;
                material.Status = "DELETED";
                material.UpdatedAt = now;
            }
        }
    }
}
