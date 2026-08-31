using Microsoft.EntityFrameworkCore;
using Content.Domain.Entities;

namespace Content.Infrastructure.Persistence.Context;

public class ContentDbContext : DbContext
{
    public ContentDbContext(DbContextOptions<ContentDbContext> options) : base(options)
    {
    }

    public DbSet<global::Content.Domain.Entities.Content> Contents => Set<global::Content.Domain.Entities.Content>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("content_service");
    }
}
