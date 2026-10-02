using Microsoft.EntityFrameworkCore;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Interfaces;
using Taxonomy.Infrastructure.Persistence.Context;

namespace Taxonomy.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IMajorRepository"/>.
/// </summary>
public class MajorRepository : IMajorRepository
{
    private readonly TaxonomyDbContext _context;

    public MajorRepository(TaxonomyDbContext context)
    {
        _context = context;
    }

    public async Task<Major?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.Majors
            .FirstOrDefaultAsync(m => m.MajorId == id, cancellationToken);
    }

    public async Task<Major?> GetByIdWithRelationsAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.Majors
            .AsNoTracking()
            .Include(m => m.CampusMajors)
                .ThenInclude(cm => cm.Campus)
            .Include(m => m.Curricula)
            .FirstOrDefaultAsync(m => m.MajorId == id, cancellationToken);
    }

    public async Task<Major?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await _context.Majors
            .FirstOrDefaultAsync(m => m.MajorCode.ToUpper() == normalizedCode, cancellationToken);
    }

    public async Task<(IEnumerable<Major> Items, int TotalCount)> GetPagedListAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Majors.AsNoTracking();

        if (isActive.HasValue)
        {
            query = query.Where(m => m.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(m =>
                m.MajorCode.ToLower().Contains(term) ||
                m.MajorName.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(m => m.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<bool> ExistsCodeAsync(string code, long? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await _context.Majors
            .AnyAsync(m => m.MajorCode.ToUpper() == normalizedCode &&
                           (!excludeId.HasValue || m.MajorId != excludeId.Value), cancellationToken);
    }

    public async Task<bool> HasLinkedAssociationsAsync(long majorId, CancellationToken cancellationToken = default)
    {
        var hasCampusMajors = await _context.CampusMajors
            .AnyAsync(cm => cm.MajorId == majorId, cancellationToken);

        if (hasCampusMajors) return true;

        var hasCurricula = await _context.Curricula
            .AnyAsync(c => c.MajorId == majorId, cancellationToken);

        return hasCurricula;
    }

    public async Task AddAsync(Major major, CancellationToken cancellationToken = default)
    {
        await _context.Majors.AddAsync(major, cancellationToken);
    }

    public void Update(Major major)
    {
        _context.Majors.Update(major);
    }

    public void Delete(Major major)
    {
        _context.Majors.Remove(major);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
