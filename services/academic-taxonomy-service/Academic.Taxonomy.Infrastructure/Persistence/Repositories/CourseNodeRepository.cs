using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
using Academic.Taxonomy.Infrastructure.Persistence.Context;

namespace Academic.Taxonomy.Infrastructure.Persistence.Repositories;

public class CourseNodeRepository : ICourseNodeRepository
{
    private readonly AcademicTaxonomyDbContext _context;

    public CourseNodeRepository(AcademicTaxonomyDbContext context)
    {
        _context = context;
    }

    public async Task<CourseNode?> GetByIdAsync(int id)
    {
        return await _context.CourseNodes
            .Include(c => c.CourseTopics).ThenInclude(ct => ct.Topic)
            .Include(c => c.MajorCourses).ThenInclude(mc => mc.Major)
            .FirstOrDefaultAsync(c => c.CourseNodeId == id);
    }

    public async Task<IEnumerable<CourseNode>> GetAllAsync()
    {
        return await _context.CourseNodes
            .Include(c => c.CourseTopics).ThenInclude(ct => ct.Topic)
            .Include(c => c.MajorCourses).ThenInclude(mc => mc.Major)
            .ToListAsync();
    }

    public async Task AddAsync(CourseNode node)
    {
        await _context.CourseNodes.AddAsync(node);
        await _context.SaveChangesAsync();
    }
}
