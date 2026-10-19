using Microsoft.EntityFrameworkCore;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Interfaces;
using Taxonomy.Infrastructure.Persistence.Context;

namespace Taxonomy.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="ISpecializationRepository"/>.
/// </summary>
public class SpecializationRepository : ISpecializationRepository
{
    private readonly TaxonomyDbContext _context;

    public SpecializationRepository(TaxonomyDbContext context)
    {
        _context = context;
    }

    public async Task<Specialization?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.Specializations
            .Include(s => s.Major)
            .FirstOrDefaultAsync(s => s.SpecializationId == id, cancellationToken);
    }

    public async Task<Specialization?> GetByIdWithRelationsAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.Specializations
            .AsNoTracking()
            .Include(s => s.Major)
            .Include(s => s.Curricula)
                .ThenInclude(c => c.CurriculumCourses)
            .FirstOrDefaultAsync(s => s.SpecializationId == id, cancellationToken);
    }

    public async Task<Specialization?> GetByCodeAsync(long majorId, string code, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await _context.Specializations
            .Include(s => s.Major)
            .FirstOrDefaultAsync(s => s.MajorId == majorId && s.SpecializationCode.ToUpper() == normalizedCode, cancellationToken);
    }

    public async Task<(IEnumerable<Specialization> Items, int TotalCount)> GetPagedListAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        long? majorId,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Specializations
            .AsNoTracking()
            .Include(s => s.Major)
            .Include(s => s.Curricula)
            .AsQueryable();

        if (majorId.HasValue)
        {
            query = query.Where(s => s.MajorId == majorId.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(s => s.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{searchTerm.Trim()}%";
            query = query.Where(s =>
                EF.Functions.ILike(s.SpecializationCode, pattern) ||
                EF.Functions.ILike(s.SpecializationName, pattern) ||
                (s.Major != null && (EF.Functions.ILike(s.Major.MajorCode, pattern) || EF.Functions.ILike(s.Major.MajorName, pattern))));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<bool> ExistsCodeAsync(long majorId, string code, long? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await _context.Specializations
            .AnyAsync(s => s.MajorId == majorId &&
                           s.SpecializationCode.ToUpper() == normalizedCode &&
                           (!excludeId.HasValue || s.SpecializationId != excludeId.Value), cancellationToken);
    }

    public async Task<bool> HasLinkedCurriculaAsync(long specializationId, CancellationToken cancellationToken = default)
    {
        return await _context.Curricula
            .AnyAsync(c => c.SpecializationId == specializationId, cancellationToken);
    }

    public async Task AddAsync(Specialization specialization, CancellationToken cancellationToken = default)
    {
        await _context.Specializations.AddAsync(specialization, cancellationToken);
    }

    public void Update(Specialization specialization)
    {
        _context.Specializations.Update(specialization);
    }

    public void Delete(Specialization specialization)
    {
        _context.Specializations.Remove(specialization);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
