using System;
using System.Threading.Tasks;

namespace Academic.Taxonomy.Application.Interfaces;

public interface IAcademicTaxonomyRepository
{
    Task<global::Academic.Taxonomy.Domain.Entities.AcademicTaxonomy?> GetByIdAsync(Guid id);
    Task AddAsync(global::Academic.Taxonomy.Domain.Entities.AcademicTaxonomy entity);
}
