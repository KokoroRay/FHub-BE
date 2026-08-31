using Microsoft.EntityFrameworkCore;
using Governance.Domain.Entities;

namespace Governance.Infrastructure.Persistence.Context;

public class GovernanceDbContext : DbContext
{
    public GovernanceDbContext(DbContextOptions<GovernanceDbContext> options) : base(options)
    {
    }

    public DbSet<global::Governance.Domain.Entities.Governance> Governances => Set<global::Governance.Domain.Entities.Governance>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("governance_service");
    }
}
