using Content.Application.DTOs.Series;
using Content.Application.Features.Queries.Series;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Content.Infrastructure.Persistence.Repositories;

// Triển khai EF Core cho ISeriesRepository quản lý chuỗi bài viết.
public sealed class SeriesRepository(ContentDbContext db) : ISeriesRepository
{
    // ─── Tìm kiếm (Find) ─────────────────────────────────────────────────────

    // Tìm chuỗi bài viết chưa bị xóa mềm kèm các mục hợp lệ (Article, Workflow, Question chưa xóa)

    public Task<Series?> FindAsync(long seriesId, CancellationToken ct) =>
        db.Series
            .Include(s => s.SeriesItems.Where(i =>
                (i.ArticleId != null && i.Article != null && i.Article.DeletedAt == null)
                || (i.WorkflowId != null && i.Workflow != null && i.Workflow.DeletedAt == null)
                || (i.QuestionId != null && i.Question != null && i.Question.DeletedAt == null)))
                .ThenInclude(i => i.Article)
            .Include(s => s.SeriesItems.Where(i =>
                (i.ArticleId != null && i.Article != null && i.Article.DeletedAt == null)
                || (i.WorkflowId != null && i.Workflow != null && i.Workflow.DeletedAt == null)
                || (i.QuestionId != null && i.Question != null && i.Question.DeletedAt == null)))
                .ThenInclude(i => i.Workflow)
            .Include(s => s.SeriesItems.Where(i =>
                (i.ArticleId != null && i.Article != null && i.Article.DeletedAt == null)
                || (i.WorkflowId != null && i.Workflow != null && i.Workflow.DeletedAt == null)
                || (i.QuestionId != null && i.Question != null && i.Question.DeletedAt == null)))
                .ThenInclude(i => i.Question)
            .SingleOrDefaultAsync(s => s.SeriesId == seriesId && s.DeletedAt == null, ct);

    // ─── Thêm mới (Add) ──────────────────────────────────────────────────────

    // Thêm chuỗi bài viết mới vào DbContext

    public void Add(Series series) => db.Series.Add(series);

    // ─── Lưu thay đổi (Save) ──────────────────────────────────────────────────

    // Lưu chuỗi bài viết trong transaction và nạp lại danh sách mục liên quan

    public async Task SaveAsync(Series series, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        if (db.Entry(series).State != EntityState.Added)
        {
            db.Entry(series).Property(s => s.Title).IsModified         = true;
            db.Entry(series).Property(s => s.Description).IsModified   = true;
            db.Entry(series).Property(s => s.CoverImageUrl).IsModified = true;
            db.Entry(series).Property(s => s.Status).IsModified        = true;
            db.Entry(series).Property(s => s.PublishedAt).IsModified   = true;
            db.Entry(series).Property(s => s.UpdatedAt).IsModified     = true;
            db.Entry(series).Property(s => s.DeletedAt).IsModified     = true;
        }

        await db.SaveChangesAsync(ct);
        await db.Entry(series).ReloadAsync(ct);
        await db.Entry(series).Collection(s => s.SeriesItems).LoadAsync(ct);
        await tx.CommitAsync(ct);
    }

    // ─── Thêm mục vào chuỗi (Add Item) ────────────────────────────────────────

    // Thêm một mục mới vào chuỗi bài viết

    public async Task AddItemAsync(SeriesItem item, CancellationToken ct)
    {
        db.SeriesItems.Add(item);
        await db.SaveChangesAsync(ct);
    }

    // ─── Xóa mục khỏi chuỗi (Remove Item) ────────────────────────────────────

    // Xóa một mục khỏi chuỗi bài viết theo SeriesItemId

    public async Task RemoveItemAsync(long seriesItemId, CancellationToken ct)
    {
        var item = await db.SeriesItems
            .FirstOrDefaultAsync(i => i.SeriesItemId == seriesItemId, ct);
        if (item is not null)
        {
            db.SeriesItems.Remove(item);
            await db.SaveChangesAsync(ct);
        }
    }

    // ─── Sắp xếp lại thứ tự (Reorder Items) ───────────────────────────────────

    // Cập nhật lại vị trí hiển thị của các mục trong chuỗi bài viết trong transaction

    public async Task ReorderItemsAsync(
        long seriesId,
        IReadOnlyList<(long SeriesItemId, int NewPosition)> positions,
        CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var items = await db.SeriesItems
            .Where(i => i.SeriesId == seriesId)
            .ToListAsync(ct);

        foreach (var (itemId, newPos) in positions)
        {
            var item = items.FirstOrDefault(i => i.SeriesItemId == itemId);
            if (item is not null)
                item.Position = newPos;
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    // ─── Danh sách (List) ─────────────────────────────────────────────────────

    // Lấy danh sách chuỗi bài viết có phân trang, tìm kiếm và sắp xếp

    public async Task<SeriesPage> ListAsync(GetSeriesListQuery request, CancellationToken ct)
    {
        var query = db.Series.AsNoTracking().Where(s => s.DeletedAt == null);

        // Lọc theo phạm vi hiển thị (của tôi hoặc đã xuất bản)
        if (request.Mine)
            query = query.Where(s => s.AuthorUserId == request.UserId);
        else
            query = query.Where(s => s.Status == "PUBLISHED");

        // Lọc theo từ khóa tìm kiếm trên tiêu đề và mô tả (escape ký tự đặc biệt LIKE)
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var sanitized = request.Search.Trim()
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");
            var pattern = $"%{sanitized}%";
            query = query.Where(s =>
                EF.Functions.ILike(s.Title, pattern, "\\")
                || (s.Description != null && EF.Functions.ILike(s.Description, pattern, "\\")));
        }

        // Sắp xếp kết quả theo tiêu chí yêu cầu
        var sorted = (request.SortBy?.ToLowerInvariant()) switch
        {
            "title_asc"      => query.OrderBy(s => s.Title).ThenByDescending(s => s.SeriesId),
            "title_desc"     => query.OrderByDescending(s => s.Title).ThenByDescending(s => s.SeriesId),
            "published_desc" => query.OrderByDescending(s => s.PublishedAt).ThenByDescending(s => s.SeriesId),
            _                => query.OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.SeriesId)
        };

        var total = await sorted.CountAsync(ct);

        var items = await sorted
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(s => new SeriesListItemDto(
                s.SeriesId,
                s.AuthorUserId,
                s.Title,
                s.Description,
                s.CoverImageUrl,
                s.Status,
                s.PublishedAt,
                s.CreatedAt,
                s.UpdatedAt,
                s.SeriesItems.Count(i =>
                    (i.ArticleId != null && i.Article != null && i.Article.DeletedAt == null)
                    || (i.WorkflowId != null && i.Workflow != null && i.Workflow.DeletedAt == null)
                    || (i.QuestionId != null && i.Question != null && i.Question.DeletedAt == null))))
            .ToListAsync(ct);

        return new SeriesPage(items, total, request.PageNumber, request.PageSize);
    }
}
