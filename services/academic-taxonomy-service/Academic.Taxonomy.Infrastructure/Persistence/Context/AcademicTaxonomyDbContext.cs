using Microsoft.EntityFrameworkCore;
using Academic.Taxonomy.Domain.Entities;

namespace Academic.Taxonomy.Infrastructure.Persistence.Context;

public class AcademicTaxonomyDbContext : DbContext
{
    public AcademicTaxonomyDbContext(DbContextOptions<AcademicTaxonomyDbContext> options) : base(options)
    {
    }

    public DbSet<AcademicTaxonomy> AcademicTaxonomies => Set<AcademicTaxonomy>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("academic_service");
    }
}
