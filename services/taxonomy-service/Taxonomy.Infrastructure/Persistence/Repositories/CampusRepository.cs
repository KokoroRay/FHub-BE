using Microsoft.EntityFrameworkCore;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Interfaces;
using Taxonomy.Infrastructure.Persistence.Context;

namespace Taxonomy.Infrastructure.Persistence.Repositories;

public class CampusRepository : ICampusRepository
{
    private readonly TaxonomyDbContext _context;

    public CampusRepository(TaxonomyDbContext context)
    {
        _context = context;
    }

    public async Task<Campus?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.Campuses
            .FirstOrDefaultAsync(c => c.CampusId == id, cancellationToken);
    }

    public async Task<Campus?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await _context.Campuses
            .FirstOrDefaultAsync(c => c.CampusCode.ToUpper() == normalizedCode, cancellationToken);
    }

    public async Task<(IEnumerable<Campus> Items, int TotalCount)> GetPagedListAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Campuses.AsNoTracking();

        if (isActive.HasValue)
        {
            query = query.Where(c => c.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(c =>
                c.CampusCode.ToLower().Contains(term) ||
                c.CampusName.ToLower().Contains(term) ||
                c.City.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<bool> ExistsCodeAsync(string code, long? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await _context.Campuses
            .AnyAsync(c => c.CampusCode.ToUpper() == normalizedCode &&
                           (!excludeId.HasValue || c.CampusId != excludeId.Value), cancellationToken);
    }

    public async Task AddAsync(Campus campus, CancellationToken cancellationToken = default)
    {
        await _context.Campuses.AddAsync(campus, cancellationToken);
    }

    public void Update(Campus campus)
    {
        _context.Campuses.Update(campus);
    }

    public void Delete(Campus campus)
    {
        _context.Campuses.Remove(campus);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
