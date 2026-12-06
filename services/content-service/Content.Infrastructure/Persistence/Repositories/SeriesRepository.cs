using Content.Application.DTOs.Series;
using Content.Application.Features.Queries.Series;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Content.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="ISeriesRepository"/>.
/// </summary>
public sealed class SeriesRepository(ContentDbContext db) : ISeriesRepository
{
    // ─── Find ─────────────────────────────────────────────────────────────────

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

    // ─── Add ──────────────────────────────────────────────────────────────────

    public void Add(Series series) => db.Series.Add(series);

    // ─── Save ─────────────────────────────────────────────────────────────────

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

    // ─── Add Item ─────────────────────────────────────────────────────────────

    public async Task AddItemAsync(SeriesItem item, CancellationToken ct)
    {
        db.SeriesItems.Add(item);
        await db.SaveChangesAsync(ct);
    }

    // ─── Remove Item ──────────────────────────────────────────────────────────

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

    // ─── Reorder Items ────────────────────────────────────────────────────────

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

    // ─── List ─────────────────────────────────────────────────────────────────

    public async Task<SeriesPage> ListAsync(GetSeriesListQuery request, CancellationToken ct)
    {
        var query = db.Series.AsNoTracking().Where(s => s.DeletedAt == null);

        // Visibility
        if (request.Mine)
            query = query.Where(s => s.AuthorUserId == request.UserId);
        else
            query = query.Where(s => s.Status == "PUBLISHED");

        // Search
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

        // Sort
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
