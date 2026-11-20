using Content.Application.DTOs.StudyMaterials;
using Content.Application.Features.Queries.StudyMaterials;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Content.Infrastructure.Persistence.Repositories;

public sealed class StudyMaterialRepository(ContentDbContext db) : IStudyMaterialRepository
{
    public Task<StudyMaterial?> FindAsync(long id, CancellationToken ct) => db.StudyMaterials
        .Include(m => m.ContentTags)
        .Include(m => m.Files)
        .SingleOrDefaultAsync(m => m.StudyMaterialId == id && m.DeletedAt == null, ct);

    public void Add(StudyMaterial material) => db.StudyMaterials.Add(material);

    public async Task SaveAsync(StudyMaterial material, CancellationToken ct)
    {
        db.ChangeTracker.DetectChanges();
        if (db.Entry(material).State != EntityState.Added)
        {
            db.Entry(material).Property(m => m.Title).IsModified = true;
            foreach (var entry in db.ChangeTracker.Entries<ContentTag>().ToArray())
            {
                if (entry.State != EntityState.Added
                    && entry.Property(t => t.StudyMaterialId).OriginalValue == material.StudyMaterialId
                    && !material.ContentTags.Contains(entry.Entity))
                {
                    entry.State = EntityState.Deleted;
                }
            }
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.SaveChangesAsync(ct);
        await db.Entry(material).ReloadAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task IncrementDownloadCountAsync(long id, CancellationToken ct)
    {
        await db.StudyMaterials
            .Where(m => m.StudyMaterialId == id && m.DeletedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.DownloadCount, m => m.DownloadCount + 1), ct);
    }

    public async Task<StudyMaterialPage> ListAsync(GetStudyMaterialsListQuery request, CancellationToken ct)
    {
        var query = db.StudyMaterials.AsNoTracking().Where(m => m.DeletedAt == null);

        if (request.Mine)
        {
            query = query.Where(m => m.UploaderUserId == request.UserId);
        }
        else
        {
            query = query.Where(m => m.Status == "PUBLISHED");
        }

        if (request.CourseId.HasValue)
        {
            query = query.Where(m => m.CourseId == request.CourseId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.MaterialType))
        {
            var normalizedType = request.MaterialType.Trim().ToUpperInvariant();
            query = query.Where(m => m.MaterialType == normalizedType);
        }

        if (request.SemanticTagId.HasValue)
        {
            query = query.Where(m => m.ContentTags.Any(t => t.SemanticTagId == request.SemanticTagId.Value));
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var sanitizedSearch = request.Search.Trim()
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");
            var pattern = $"%{sanitizedSearch}%";

            query = query.Where(m => EF.Functions.ILike(m.Title, pattern, "\\")
                                  || (m.Description != null && EF.Functions.ILike(m.Description, pattern, "\\")));
        }

        var sortedQuery = (request.SortBy?.ToLowerInvariant()) switch
        {
            "createdat_asc" => query.OrderBy(m => m.CreatedAt).ThenBy(m => m.StudyMaterialId),
            "title_asc" => query.OrderBy(m => m.Title).ThenByDescending(m => m.StudyMaterialId),
            "title_desc" => query.OrderByDescending(m => m.Title).ThenByDescending(m => m.StudyMaterialId),
            "downloads_desc" => query.OrderByDescending(m => m.DownloadCount).ThenByDescending(m => m.StudyMaterialId),
            _ => query.OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.StudyMaterialId)
        };

        var total = await sortedQuery.CountAsync(ct);
        var rawItems = await sortedQuery
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(m => new StudyMaterialListItemDto(
                m.StudyMaterialId,
                m.UploaderUserId,
                m.CourseId,
                m.Title,
                m.Description,
                m.MaterialType,
                m.FileName,
                m.FileSizeBytes,
                m.MimeType,
                m.ExternalUrl,
                m.IsPinned,
                m.Status,
                m.DownloadCount,
                m.CreatedAt,
                m.UpdatedAt,
                m.ContentTags.OrderBy(t => t.SemanticTagId).Select(t => t.SemanticTagId).ToArray(),
                m.Files
                    .OrderBy(f => f.DisplayOrder)
                    .ThenBy(f => f.StudyMaterialFileId)
                    .Select(f => new StudyMaterialFileDto(
                        f.StudyMaterialFileId,
                        f.FileName,
                        f.FileSizeBytes,
                        f.MimeType,
                        f.DisplayOrder))
                    .ToArray()))
            .ToListAsync(ct);

        var items = rawItems.Select(item =>
        {
            if (item.MaterialType == "FILE" && (item.Files is null || item.Files.Count == 0) && !string.IsNullOrWhiteSpace(item.FileName))
            {
                return item with
                {
                    Files = [new StudyMaterialFileDto(0, item.FileName, item.FileSizeBytes ?? 0, item.MimeType, 0)]
                };
            }
            return item;
        }).ToList();

        return new StudyMaterialPage(items, total, request.PageNumber, request.PageSize);
    }
}
