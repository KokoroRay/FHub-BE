using Content.Application.DTOs.Workflows;
using Content.Application.Features.Queries.Workflows;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Content.Infrastructure.Persistence.Repositories;

// Triển khai EF Core cho IWorkflowRepository.
// Các truy vấn đọc dùng AsNoTracking; thao tác ghi dùng transaction để đảm bảo toàn vẹn
// (đặc biệt khi thay thế toàn bộ các bước trong Update).
public sealed class WorkflowRepository(ContentDbContext db) : IWorkflowRepository
{
    // ─── Tìm kiếm (Find) ────────────────────────────────────────────────────

    // Tìm workflow chưa bị xóa mềm kèm các bước thực hiện và thẻ ngữ nghĩa

    public Task<Workflow?> FindAsync(long id, CancellationToken ct) =>
        db.Workflows
            .Include(w => w.WorkflowSteps)
            .Include(w => w.ContentTags)
            .SingleOrDefaultAsync(w => w.WorkflowId == id && w.DeletedAt == null, ct);

    // ─── Thêm mới (Add) ─────────────────────────────────────────────────────

    // Thêm workflow mới vào DbContext

    public void Add(Workflow workflow) => db.Workflows.Add(workflow);

    // ─── Lưu thay đổi (Save) ─────────────────────────────────────────────────

    // Lưu workflow trong transaction: xử lý thay thế bước, thẻ ngữ nghĩa và dọn SeriesItems khi xóa mềm

    public async Task SaveAsync(Workflow workflow, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        if (db.Entry(workflow).State != EntityState.Added)
        {
            // Đánh dấu tường minh các thuộc tính cơ bản đã thay đổi trên entity
            db.Entry(workflow).Property(w => w.Title).IsModified = true;
            db.Entry(workflow).Property(w => w.Summary).IsModified = true;
            db.Entry(workflow).Property(w => w.CourseId).IsModified = true;
            db.Entry(workflow).Property(w => w.Status).IsModified = true;
            db.Entry(workflow).Property(w => w.PublishedAt).IsModified = true;
            db.Entry(workflow).Property(w => w.UpdatedAt).IsModified = true;
            db.Entry(workflow).Property(w => w.DeletedAt).IsModified = true;

            // Xử lý thay thế các bước: xóa những bước đã bị gỡ khỏi collection
            foreach (var entry in db.ChangeTracker.Entries<WorkflowStep>().ToArray())
            {
                if (entry.State != EntityState.Added
                    && entry.Property(s => s.WorkflowId).OriginalValue == workflow.WorkflowId
                    && !workflow.WorkflowSteps.Contains(entry.Entity))
                {
                    entry.State = EntityState.Deleted;
                }
            }

            // Xử lý thay thế thẻ: xóa những thẻ đã bị gỡ khỏi collection
            foreach (var entry in db.ChangeTracker.Entries<ContentTag>().ToArray())
            {
                if (entry.State != EntityState.Added
                    && entry.Property(t => t.WorkflowId).OriginalValue == workflow.WorkflowId
                    && !workflow.ContentTags.Contains(entry.Entity))
                {
                    entry.State = EntityState.Deleted;
                }
            }
        }

        if (workflow.DeletedAt != null)
        {
            var orphanSeriesItems = await db.SeriesItems
                .Where(i => i.WorkflowId == workflow.WorkflowId)
                .ToListAsync(ct);
            if (orphanSeriesItems.Count > 0)
                db.SeriesItems.RemoveRange(orphanSeriesItems);
        }

        await db.SaveChangesAsync(ct);
        await db.Entry(workflow).ReloadAsync(ct);

        // Nạp lại các navigation properties để DTO trả về khớp với dữ liệu đã lưu
        await db.Entry(workflow).Collection(w => w.WorkflowSteps).LoadAsync(ct);
        await db.Entry(workflow).Collection(w => w.ContentTags).LoadAsync(ct);

        await transaction.CommitAsync(ct);
    }

    // ─── Danh sách (List) ────────────────────────────────────────────────────

    // Lấy danh sách workflow có phân trang, bộ lọc và tìm kiếm

    public async Task<WorkflowPage> ListAsync(GetWorkflowsListQuery request, CancellationToken ct)
    {
        var query = db.Workflows.AsNoTracking().Where(w => w.DeletedAt == null);

        // Lọc theo quyền sở hữu hoặc trạng thái đã xuất bản
        if (request.Mine)
            query = query.Where(w => w.AuthorUserId == request.UserId);
        else
            query = query.Where(w => w.Status == "PUBLISHED");

        // Lọc theo mã môn học
        if (request.CourseId.HasValue)
            query = query.Where(w => w.CourseId == request.CourseId.Value);

        // Tìm kiếm không phân biệt hoa thường trên tiêu đề và tóm tắt
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var sanitized = request.Search.Trim()
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");
            var pattern = $"%{sanitized}%";

            query = query.Where(w =>
                EF.Functions.ILike(w.Title, pattern, "\\")
                || (w.Summary != null && EF.Functions.ILike(w.Summary, pattern, "\\")));
        }

        // Sắp xếp kết quả theo tiêu chí yêu cầu
        var sorted = (request.SortBy?.ToLowerInvariant()) switch
        {
            "createdat_asc"  => query.OrderBy(w => w.CreatedAt).ThenBy(w => w.WorkflowId),
            "title_asc"      => query.OrderBy(w => w.Title).ThenByDescending(w => w.WorkflowId),
            "title_desc"     => query.OrderByDescending(w => w.Title).ThenByDescending(w => w.WorkflowId),
            "published_desc" => query.OrderByDescending(w => w.PublishedAt).ThenByDescending(w => w.WorkflowId),
            _                => query.OrderByDescending(w => w.CreatedAt).ThenByDescending(w => w.WorkflowId)
        };

        var total = await sorted.CountAsync(ct);

        var items = await sorted
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(w => new WorkflowListItemDto(
                w.WorkflowId,
                w.AuthorUserId,
                w.CourseId,
                w.Title,
                w.Summary,
                w.IsPinned,
                w.AreCommentsLocked,
                w.Status,
                w.PublishedAt,
                w.CreatedAt,
                w.UpdatedAt,
                w.WorkflowSteps.Count(s => s.WorkflowId == w.WorkflowId),
                w.ContentTags.OrderBy(t => t.SemanticTagId).Select(t => t.SemanticTagId).ToArray()))
            .ToListAsync(ct);

        return new WorkflowPage(items, total, request.PageNumber, request.PageSize);
    }
}
