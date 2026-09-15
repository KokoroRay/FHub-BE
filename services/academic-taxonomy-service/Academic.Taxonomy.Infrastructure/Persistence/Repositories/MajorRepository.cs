using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
using Academic.Taxonomy.Infrastructure.Persistence.Context;

namespace Academic.Taxonomy.Infrastructure.Persistence.Repositories;

public class MajorRepository : IMajorRepository
{
    private readonly AcademicTaxonomyDbContext _context;

    public MajorRepository(AcademicTaxonomyDbContext context)
    {
        _context = context;
    }

    public async Task<Major?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Majors
            .Include(m => m.CampusMajors)
            .ThenInclude(cm => cm.Campus)
            .FirstOrDefaultAsync(m => m.MajorId == id, cancellationToken);
    }

    public async Task<IEnumerable<Major>> GetAllAsync(string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        IQueryable<Major> query = _context.Majors
            .Include(m => m.CampusMajors)
            .ThenInclude(cm => cm.Campus)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(m => m.MajorName.ToLower().Contains(term) || m.MajorCode.ToLower().Contains(term));
        }

        return await query.OrderBy(m => m.MajorId).ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Majors.AnyAsync(m => m.MajorId == id, cancellationToken);
    }

    public async Task<bool> IsNameUniqueAsync(string majorName, int campusId, int? excludeMajorId = null, CancellationToken cancellationToken = default)
    {
        var normalizedName = majorName.Trim().ToLower();
        var query = _context.CampusMajors
            .Include(cm => cm.Major)
            .Where(cm => cm.CampusId == campusId && cm.Major!.MajorName.ToLower() == normalizedName);

        if (excludeMajorId.HasValue)
        {
            query = query.Where(cm => cm.MajorId != excludeMajorId.Value);
        }

        return !await query.AnyAsync(cancellationToken);
    }

    public async Task<bool> IsInUseAsync(int majorId, CancellationToken cancellationToken = default)
    {
        return await _context.MajorCourses.AnyAsync(c => c.MajorId == majorId, cancellationToken);
    }

    public async Task AddAsync(Major major, CancellationToken cancellationToken = default)
    {
        await _context.Majors.AddAsync(major, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Major major, CancellationToken cancellationToken = default)
    {
        _context.Majors.Update(major);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Major major, CancellationToken cancellationToken = default)
    {
        _context.Majors.Remove(major);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
