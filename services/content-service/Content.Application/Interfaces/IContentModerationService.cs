using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Content.Application.DTOs.Moderation;

namespace Content.Application.Interfaces;

// Giao diện dịch vụ kiểm duyệt nội dung tự động (2 lớp AI) và xử lý khiếu nại.
public interface IContentModerationService
{
    // Quét kiểm duyệt 2 lớp (Fast Heuristic -> OpenAI Moderation API); tự động cách ly và báo tác giả nếu vi phạm nặng.
    Task<ContentScanResult> ScanAndModerateAsync(ContentScanRequest request, CancellationToken ct = default);

    // Gửi khiếu nại cho nội dung đang bị cách ly trong thời hạn 3 ngày.
    Task<bool> SubmitAppealAsync(long userId, SubmitAppealRequest request, CancellationToken ct = default);

    // Lấy danh sách tất cả nội dung đang bị cách ly của một người dùng.
    Task<List<QuarantinedItemDto>> GetUserQuarantinedItemsAsync(long userId, CancellationToken ct = default);

    // Lấy hàng đợi kiểm duyệt dành cho nhân viên/kiểm duyệt viên (PENDING_REVIEW và APPEAL_PENDING).
    Task<List<ModerationQueueItemDto>> GetModerationQueueAsync(string? statusFilter = null, CancellationToken ct = default);

    // Xử lý quyết định duyệt/từ chối từ kiểm duyệt viên; xóa vĩnh viễn nếu bị từ chối đủ 3 lần.
    Task<bool> ProcessOperatorDecisionAsync(long staffId, OperatorDecisionRequest request, CancellationToken ct = default);

    // Dọn dẹp các nội dung đã quá hạn khiếu nại 3 ngày mà không được duyệt lại.
    Task<int> PurgeExpiredQuarantinedItemsAsync(CancellationToken ct = default);
}
