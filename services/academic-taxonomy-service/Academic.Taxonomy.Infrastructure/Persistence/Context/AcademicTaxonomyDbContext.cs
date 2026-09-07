using Microsoft.EntityFrameworkCore;
using Academic.Taxonomy.Domain.Entities;

namespace Academic.Taxonomy.Infrastructure.Persistence.Context;

public class AcademicTaxonomyDbContext : DbContext
{
    public AcademicTaxonomyDbContext(DbContextOptions<AcademicTaxonomyDbContext> options) : base(options)
    {
    }

    public DbSet<Campus> Campuses => Set<Campus>();
    public DbSet<Major> Majors => Set<Major>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<CourseNode> CourseNodes => Set<CourseNode>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("academic_service");

        modelBuilder.Entity<Campus>(entity =>
        {
            entity.ToTable("campus", "academic_service");
            entity.HasKey(e => e.CampusId);
            entity.Property(e => e.CampusName).HasMaxLength(255).IsRequired();
        });

        modelBuilder.Entity<Major>(entity =>
        {
            entity.ToTable("major", "academic_service");
            entity.HasKey(e => e.MajorId);
            entity.Property(e => e.MajorName).HasMaxLength(255).IsRequired();

            entity.HasOne(e => e.Campus)
                  .WithMany()
                  .HasForeignKey(e => e.CampusId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Topic>(entity =>
        {
            entity.ToTable("topic", "academic_service");
            entity.HasKey(e => e.TopicId);
            entity.Property(e => e.TopicName).HasMaxLength(255).IsRequired();
        });

        modelBuilder.Entity<CourseNode>(entity =>
        {
            entity.ToTable("coursenode", "academic_service");
            entity.HasKey(e => e.CourseNodeId);
            entity.Property(e => e.CourseCode).HasMaxLength(50).IsRequired();
            entity.Property(e => e.CourseName).HasMaxLength(255).IsRequired();

            entity.HasOne(e => e.Topic)
                  .WithMany()
                  .HasForeignKey(e => e.TopicId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Major)
                  .WithMany()
                  .HasForeignKey(e => e.MajorId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
