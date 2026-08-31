using System.Collections.Generic;
using System.Threading.Tasks;
using Academic.Taxonomy.Domain.Entities;

namespace Academic.Taxonomy.Application.Interfaces;

public interface ICourseNodeRepository
{
    Task<CourseNode?> GetByIdAsync(int id);
    Task<IEnumerable<CourseNode>> GetAllAsync();
    Task AddAsync(CourseNode node);
}
