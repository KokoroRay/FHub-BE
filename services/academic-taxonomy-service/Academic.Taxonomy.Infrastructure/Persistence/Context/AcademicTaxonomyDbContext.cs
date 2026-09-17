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

        // Ánh xạ Campus → bảng Academic_Campus (schema public, theo DB script mới)
        modelBuilder.Entity<Campus>(entity =>
        {
            entity.ToTable("Academic_Campus");
            entity.HasKey(e => e.CampusId);

            entity.Property(e => e.CampusCode)
                  .HasMaxLength(20)
                  .IsRequired();

            entity.HasIndex(e => e.CampusCode)
                  .IsUnique()
                  .HasDatabaseName("UQ_Academic_Campus_CampusCode");

            entity.Property(e => e.CampusName)
                  .HasMaxLength(150)
                  .IsRequired();

            entity.Property(e => e.Address)
                  .HasMaxLength(300);

            entity.Property(e => e.IsActive)
                  .HasDefaultValue(true);

            entity.Property(e => e.CreatedAt)
                  .HasColumnType("timestamptz")
                  .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property(e => e.UpdatedAt)
                  .HasColumnType("timestamptz");
        });

        // Ánh xạ Major → bảng Academic_Major
        modelBuilder.Entity<Major>(entity =>
        {
            entity.ToTable("Academic_Major");
            entity.HasKey(e => e.MajorId);
            entity.Property(e => e.MajorName).HasMaxLength(150).IsRequired();

            entity.HasOne(e => e.Campus)
                  .WithMany()
                  .HasForeignKey(e => e.CampusId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Ánh xạ Topic → bảng Academic_Topic
        modelBuilder.Entity<Topic>(entity =>
        {
            entity.ToTable("Academic_Topic");
            entity.HasKey(e => e.TopicId);
            entity.Property(e => e.TopicName).HasMaxLength(150).IsRequired();
        });

        // Ánh xạ CourseNode → bảng Academic_CourseNode
        modelBuilder.Entity<CourseNode>(entity =>
        {
            entity.ToTable("Academic_CourseNode");
            entity.HasKey(e => e.CourseNodeId);
            entity.Property(e => e.CourseCode).HasMaxLength(20).IsRequired();
            entity.Property(e => e.CourseName).HasMaxLength(200).IsRequired();
        });
    }
}
