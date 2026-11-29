using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Governance.Application.DTOs.Common;
using Governance.Application.DTOs.Reports;
using Governance.Application.Features.Queries.Reports;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Governance.Infrastructure.Persistence.Repositories;

// Repository EF Core quản lý báo cáo vi phạm nội dung và gửi lệnh kiểm duyệt sang Content Service
public sealed class ContentReportRepository(GovernanceDbContext db) : IContentReportRepository
{
    // Tìm báo cáo vi phạm theo ID ở chế độ chỉ đọc (AsNoTracking)
    public Task<ContentReport?> FindAsync(long id, CancellationToken ct = default)
        => db.ContentReports.AsNoTracking().FirstOrDefaultAsync(x => x.ContentReportId == id, ct);

    // Lấy báo cáo vi phạm kèm danh sách biện pháp xử lý để cập nhật trạng thái
    public Task<ContentReport?> GetByIdAsync(long id, CancellationToken ct = default)
        => db.ContentReports
            .Include(x => x.GovernanceActions)
            .FirstOrDefaultAsync(x => x.ContentReportId == id, ct);

    // Lấy chi tiết báo cáo vi phạm kèm bản xem trước nội dung bị báo cáo và lịch sử hành động
    public async Task<ContentReportDetailDto?> GetDetailByIdAsync(long id, CancellationToken ct = default)
    {
        var report = await db.ContentReports
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ContentReportId == id, ct);

        if (report is null) return null;

        // Truy vấn lịch sử các biện pháp kiểm duyệt gắn với báo cáo này
        var actions = await db.GovernanceActions
            .AsNoTracking()
            .Where(a => a.ContentReportId == id)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new ReportGovernanceActionDto(
                a.GovernanceActionId,
                a.ActionType,
                a.Reason,
                a.PerformedByGovernanceAccountId,
                a.StartsAt,
                a.ExpiresAt,
                a.CreatedAt
            ))
            .ToListAsync(ct);

        // Lấy thông tin xem trước của nội dung bị báo cáo từ các bảng projection
        var preview = await FetchReportedContentPreviewAsync(report.TargetType, report.TargetId, ct);

        return new ContentReportDetailDto(
            report.ContentReportId,
            report.ReporterUserId,
            report.ReviewerGovernanceAccountId,
            report.TargetType,
            report.TargetId,
            report.ReasonCode,
            report.Description,
            report.EvidenceUrl,
            report.Status,
            report.ResolutionNote,
            report.SubmittedAt,
            report.ReviewedAt,
            preview,
            actions
        );
    }

    // Lấy danh sách báo cáo vi phạm có phân trang và lọc theo trạng thái, loại nội dung, mã lý do
    public async Task<PagedResult<ContentReportDto>> ListAsync(GetReportsQuery query, CancellationToken ct = default)
    {
        var q = db.ContentReports.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Status) && !query.Status.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var statusUpper = query.Status.Trim().ToUpperInvariant();
            q = q.Where(x => x.Status.ToUpper() == statusUpper);
        }

        if (!string.IsNullOrWhiteSpace(query.TargetType) && !query.TargetType.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var targetTypeUpper = query.TargetType.Trim().ToUpperInvariant();
            q = q.Where(x => x.TargetType.ToUpper() == targetTypeUpper);
        }

        if (!string.IsNullOrWhiteSpace(query.ReasonCode) && !query.ReasonCode.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var reasonCodeUpper = query.ReasonCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.ReasonCode.ToUpper() == reasonCodeUpper);
        }

        var total = await q.CountAsync(ct);

        var page = query.PageNumber < 1 ? 1 : query.PageNumber;
        var size = query.PageSize < 1 ? 20 : (query.PageSize > 100 ? 100 : query.PageSize);

        var items = await q.OrderByDescending(x => x.SubmittedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(r => new ContentReportDto(
                r.ContentReportId,
                r.ReporterUserId,
                r.ReviewerGovernanceAccountId,
                r.TargetType,
                r.TargetId,
                r.ReasonCode,
                r.Description,
                r.EvidenceUrl,
                r.Status,
                r.ResolutionNote,
                r.SubmittedAt,
                r.ReviewedAt))
            .ToListAsync(ct);

        return PagedResult<ContentReportDto>.Create(items, total, page, size);
    }

    // Gửi lệnh kiểm duyệt nội dung (ẩn/hiện/khóa/mở khóa) qua hàng đợi outbox trong cùng transaction với quyết định báo cáo
    public async Task<bool> ApplyContentModerationActionAsync(string targetType, long targetId, string actionType, CancellationToken ct = default)
    {
        var target = targetType.Trim().ToUpperInvariant();
        var action = actionType.Trim().ToUpperInvariant();
        if (target is not ("QUESTION" or "DISCUSSION" or "ARTICLE" or "ANSWER" or "COMMENT" or "WORKFLOW")) return false;
        if (action is not ("HIDE_CONTENT" or "UNHIDE_CONTENT" or "LOCK_DISCUSSION" or "UNLOCK_DISCUSSION")) return false;
        if (action is "LOCK_DISCUSSION" or "UNLOCK_DISCUSSION" && target is not ("QUESTION" or "DISCUSSION")) return false;
        await using var transaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(ct) : null;
        // Lưu thay đổi báo cáo và đưa lệnh kiểm duyệt vào outbox trong cùng một transaction
        await db.SaveChangesAsync(ct);
        await db.EnqueueCommand("content.moderation.requested", targetId.ToString(), new { targetType = target, targetId, action }, ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return true; // Đã ghi nhận lệnh; Content Service sẽ tiêu thụ sự kiện và tự cập nhật dữ liệu của mình
    }

    // Thêm mới báo cáo vi phạm vào ChangeTracker
    public async Task AddAsync(ContentReport report, CancellationToken ct = default)
    {
        await db.ContentReports.AddAsync(report, ct);
    }

    // Đánh dấu cập nhật báo cáo vi phạm
    public Task UpdateAsync(ContentReport report, CancellationToken ct = default)
    {
        db.ContentReports.Update(report);
        return Task.CompletedTask;
    }

    // Lưu các thay đổi xuống cơ sở dữ liệu
    public Task SaveChangesAsync(CancellationToken ct = default)
        => db.SaveChangesAsync(ct);

    // Truy vấn trực tiếp các bảng projection (Read_Content_*) để lấy bản xem trước của nội dung bị báo cáo
    private async Task<ReportedContentPreviewDto?> FetchReportedContentPreviewAsync(
        string targetType,
        long targetId,
        CancellationToken ct)
    {
        try
        {
            var conn = db.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open)
            {
                await conn.OpenAsync(ct);
            }

            var norm = targetType.Trim().ToUpperInvariant();
            string sql;

            // Chọn truy vấn SQL tương ứng với loại nội dung (Question, Article, Answer, Comment, Workflow)
            if (norm is "QUESTION" or "DISCUSSION")
            {
                sql = @"
                    SELECT ""QuestionId"", ""AuthorUserId"", ""Title"", ""Body"", ""Status"", ""DeletedAt"", ""AreCommentsLocked"", ""CreatedAt""
                    FROM ""Governance"".""Read_Content_Questions""
                    WHERE ""QuestionId"" = @id;";
            }
            else if (norm is "ARTICLE")
            {
                sql = @"
                    SELECT ""ArticleId"", ""AuthorUserId"", ""Title"", COALESCE(""Content"", ""Summary"") AS ""Body"", ""Status"", ""DeletedAt"", NULL::BOOLEAN AS ""AreCommentsLocked"", ""CreatedAt""
                    FROM ""Governance"".""Read_Content_Articles""
                    WHERE ""ArticleId"" = @id;";
            }
            else if (norm is "ANSWER")
            {
                sql = @"
                    SELECT ""AnswerId"", ""AuthorUserId"", NULL::VARCHAR AS ""Title"", ""Body"", (CASE WHEN ""DeletedAt"" IS NOT NULL THEN 'HIDDEN' ELSE 'ACTIVE' END) AS ""Status"", ""DeletedAt"", NULL::BOOLEAN AS ""AreCommentsLocked"", ""CreatedAt""
                    FROM ""Governance"".""Read_Content_Answers""
                    WHERE ""AnswerId"" = @id;";
            }
            else if (norm is "COMMENT")
            {
                sql = @"
                    SELECT ""CommentId"", ""AuthorUserId"", NULL::VARCHAR AS ""Title"", ""Body"", (CASE WHEN ""DeletedAt"" IS NOT NULL THEN 'HIDDEN' ELSE 'ACTIVE' END) AS ""Status"", ""DeletedAt"", NULL::BOOLEAN AS ""AreCommentsLocked"", ""CreatedAt""
                    FROM ""Governance"".""Read_Content_Comments""
                    WHERE ""CommentId"" = @id;";
            }
            else if (norm is "WORKFLOW")
            {
                sql = @"
                    SELECT ""WorkflowId"", ""AuthorUserId"", ""Title"", ""Description"" AS ""Body"", ""Status"", ""DeletedAt"", NULL::BOOLEAN AS ""AreCommentsLocked"", ""CreatedAt""
                    FROM ""Governance"".""Read_Content_Workflows""
                    WHERE ""WorkflowId"" = @id;";
            }
            else
            {
                return null;
            }

            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            var param = cmd.CreateParameter();
            param.ParameterName = "@id";
            param.Value = targetId;
            cmd.Parameters.Add(param);

            using var reader = await cmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                return new ReportedContentPreviewDto(
                    TargetType: norm,
                    TargetId: reader.GetInt64(0),
                    AuthorUserId: reader.GetInt64(1),
                    Title: reader.IsDBNull(2) ? null : reader.GetString(2),
                    Body: reader.IsDBNull(3) ? null : reader.GetString(3),
                    Status: reader.IsDBNull(4) ? null : reader.GetString(4),
                    IsDeleted: !reader.IsDBNull(5),
                    AreCommentsLocked: reader.IsDBNull(6) ? null : reader.GetBoolean(6),
                    CreatedAt: reader.GetDateTime(7)
                );
            }
        }
        catch
        {
            // Bỏ qua lỗi và trả về null nếu bảng projection hoặc kết nối chưa sẵn sàng
        }

        return null;
    }
}
