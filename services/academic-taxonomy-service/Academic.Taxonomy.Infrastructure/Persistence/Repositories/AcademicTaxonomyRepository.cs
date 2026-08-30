using System;
using System.Threading.Tasks;
using Academic.Taxonomy.Application.Interfaces;

namespace Academic.Taxonomy.Infrastructure.Persistence.Repositories;

public class AcademicTaxonomyRepository : IAcademicTaxonomyRepository
{
    public Task<global::Academic.Taxonomy.Domain.Entities.AcademicTaxonomy?> GetByIdAsync(Guid id) => Task.FromResult<global::Academic.Taxonomy.Domain.Entities.AcademicTaxonomy?>(null);
    public Task AddAsync(global::Academic.Taxonomy.Domain.Entities.AcademicTaxonomy entity) => Task.CompletedTask;
}
