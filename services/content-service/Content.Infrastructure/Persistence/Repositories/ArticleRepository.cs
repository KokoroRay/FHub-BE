using Content.Application.DTOs.Articles;
using Content.Application.Features.Queries.Articles;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Content.Infrastructure.Persistence.Repositories;

public sealed class ArticleRepository(ContentDbContext db) : IArticleRepository
{
    public Task<Article?> FindAsync(long id, CancellationToken ct) => db.Articles
        .Include(a => a.ContentTags).SingleOrDefaultAsync(a => a.ArticleId == id && a.DeletedAt == null, ct);
    public void Add(Article article) => db.Articles.Add(article);

    public async Task SaveAsync(Article article, CancellationToken ct)
    {
        db.ChangeTracker.DetectChanges();
        if (db.Entry(article).State != EntityState.Added)
        {
            // Tags-only updates must also check and bump the article's xmin token.
            db.Entry(article).Property(a => a.Title).IsModified = true;
            foreach (var entry in db.ChangeTracker.Entries<ContentTag>().ToArray())
                if (entry.State != EntityState.Added && entry.Property(t => t.ArticleId).OriginalValue == article.ArticleId
                    && !article.ContentTags.Contains(entry.Entity))
                    entry.State = EntityState.Deleted;
        }
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (article.DeletedAt != null)
        {
            var orphanSeriesItems = await db.SeriesItems
                .Where(i => i.ArticleId == article.ArticleId)
                .ToListAsync(ct);
            if (orphanSeriesItems.Count > 0)
                db.SeriesItems.RemoveRange(orphanSeriesItems);
        }
        await db.SaveChangesAsync(ct);
        // Read trigger-maintained UpdatedAt while the write lock is still held.
        await db.Entry(article).ReloadAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task<ArticlePage> ListAsync(GetArticlesQuery request, CancellationToken ct)
    {
        // Lọc ngay từ đầu các bài viết chưa bị soft-delete và tuân thủ đúng ArticleType (ARTICLE, CAREER_ARTICLE, INDUSTRY_ARTICLE hoặc NEWS)
        var query = request.ArticleType == "ALUMNI_ALL"
            ? db.Articles.AsNoTracking().Where(a => a.DeletedAt == null && (a.ArticleType == "CAREER_ARTICLE" || a.ArticleType == "INDUSTRY_ARTICLE" || a.ArticleType == "ARTICLE"))
            : db.Articles.AsNoTracking().Where(a => a.DeletedAt == null && a.ArticleType == request.ArticleType);
        
        if (request.Mine)
        {
            // Nếu tác giả muốn xem bài của chính mình, phải cho phép xem cả DRAFT
            if (request.ArticleType == "NEWS")
                query = query.Where(a => a.AuthorStaffId == request.AuthorStaffId && (a.Status == "DRAFT" || a.Status == "PUBLISHED"));
            else
                query = query.Where(a => a.AuthorUserId == request.UserId && (a.Status == "DRAFT" || a.Status == "PUBLISHED"));
        }
        else
        {
            // Mặc định khách ngoài chỉ xem bài PUBLISHED
            query = query.Where(a => a.Status == "PUBLISHED");
        }
        
        if (request.Status is not null) query = query.Where(a => a.Status == request.Status);
        if (request.AuthorUserId.HasValue) query = query.Where(a => a.AuthorUserId == request.AuthorUserId);
        if (request.AuthorStaffId.HasValue && !request.Mine) query = query.Where(a => a.AuthorStaffId == request.AuthorStaffId);
        if (request.SemanticTagId.HasValue) query = query.Where(a => a.ContentTags.Any(t => t.SemanticTagId == request.SemanticTagId));
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var pattern = "%" + request.Search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(a => EF.Functions.ILike(a.Title, pattern, "\\"));
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.ArticleId)
            .Skip((request.PageNumber - 1) * request.PageSize).Take(request.PageSize)
            .Select(a => new ArticleListItem(a.ArticleId, a.AuthorUserId, a.Title, a.Summary, a.CoverImageUrl,
                a.Status, a.PublishedAt, a.CreatedAt, a.Version,
                a.ContentTags.OrderBy(t => t.SemanticTagId).Select(t => t.SemanticTagId).ToArray(),
                a.AuthorStaffId, a.ArticleType))
            .ToListAsync(ct);
        return new(items, total, request.PageNumber, request.PageSize);
    }
}
