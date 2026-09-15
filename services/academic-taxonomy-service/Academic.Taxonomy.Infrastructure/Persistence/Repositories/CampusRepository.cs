using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
using Academic.Taxonomy.Infrastructure.Persistence.Context;

namespace Academic.Taxonomy.Infrastructure.Persistence.Repositories;

public class CampusRepository : ICampusRepository
{
    private readonly AcademicTaxonomyDbContext _context;

    public CampusRepository(AcademicTaxonomyDbContext context)
    {
        _context = context;
    }

    public async Task<Campus?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Campuses.FirstOrDefaultAsync(c => c.CampusId == id, cancellationToken);
    }

    public async Task<IEnumerable<Campus>> GetAllAsync(string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        IQueryable<Campus> query = _context.Campuses.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(c => c.CampusName.ToLower().Contains(term));
        }

        return await query.OrderBy(c => c.CampusId).ToListAsync(cancellationToken);
    }

    public async Task<Campus?> GetByNameAsync(string campusName, CancellationToken cancellationToken = default)
    {
        var normalizedName = campusName.Trim().ToLower();
        return await _context.Campuses.FirstOrDefaultAsync(
            c => c.CampusName.ToLower() == normalizedName, cancellationToken);
    }

    public async Task AddAsync(Campus campus, CancellationToken cancellationToken = default)
    {
        await _context.Campuses.AddAsync(campus, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Campus campus, CancellationToken cancellationToken = default)
    {
        _context.Campuses.Update(campus);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Campus campus, CancellationToken cancellationToken = default)
    {
        _context.Campuses.Remove(campus);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Campuses.AnyAsync(c => c.CampusId == id, cancellationToken);
    }

    public async Task<bool> IsInUseAsync(int campusId, CancellationToken cancellationToken = default)
    {
        return await _context.CampusMajors.AnyAsync(cm => cm.CampusId == campusId, cancellationToken);
    }
}
