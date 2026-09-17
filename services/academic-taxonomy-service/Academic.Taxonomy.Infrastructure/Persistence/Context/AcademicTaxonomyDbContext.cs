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
    public DbSet<CampusMajor> CampusMajors => Set<CampusMajor>();
    public DbSet<CourseNode> CourseNodes => Set<CourseNode>();
    public DbSet<MajorCourse> MajorCourses => Set<MajorCourse>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<CourseTopic> CourseTopics => Set<CourseTopic>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("academic_service");

        // Ánh xạ Campus → bảng Academic_Campus (schema public, theo DB script mới)
        modelBuilder.Entity<Campus>(entity =>
        {
            entity.ToTable("Academic_Campus");
            entity.HasKey(e => e.CampusId);
            entity.HasIndex(e => e.CampusCode).IsUnique();
            entity.Property(e => e.CampusCode).HasMaxLength(20).IsRequired();
            entity.Property(e => e.CampusName).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Address).HasMaxLength(300);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<Major>(entity =>
        {
            entity.ToTable("Academic_Major");
            entity.HasKey(e => e.MajorId);
            entity.HasIndex(e => e.MajorCode).IsUnique();
            entity.Property(e => e.MajorCode).HasMaxLength(20).IsRequired();
            entity.Property(e => e.MajorName).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<CampusMajor>(entity =>
        {
            entity.ToTable("Academic_CampusMajors");
            entity.HasKey(e => e.CampusMajorId);
            entity.HasIndex(e => new { e.CampusId, e.MajorId }).IsUnique();
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.AssignedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.Campus)
                  .WithMany(c => c.CampusMajors)
                  .HasForeignKey(e => e.CampusId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Major)
                  .WithMany(m => m.CampusMajors)
                  .HasForeignKey(e => e.MajorId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CourseNode>(entity =>
        {
            entity.ToTable("Academic_CourseNode");
            entity.HasKey(e => e.CourseNodeId);
            entity.HasIndex(e => e.CourseCode).IsUnique();
            entity.Property(e => e.CourseCode).HasMaxLength(20).IsRequired();
            entity.Property(e => e.CourseName).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Credits).HasDefaultValue(3);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<MajorCourse>(entity =>
        {
            entity.ToTable("Academic_MajorCourses");
            entity.HasKey(e => e.MajorCourseId);
            entity.HasIndex(e => new { e.MajorId, e.CourseNodeId }).IsUnique();
            entity.Property(e => e.IsCompulsory).HasDefaultValue(true);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.AssignedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.Major)
                  .WithMany(m => m.MajorCourses)
                  .HasForeignKey(e => e.MajorId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.CourseNode)
                  .WithMany(c => c.MajorCourses)
                  .HasForeignKey(e => e.CourseNodeId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Ánh xạ Topic → bảng Academic_Topic
        modelBuilder.Entity<Topic>(entity =>
        {
            entity.ToTable("Academic_Topic");
            entity.HasKey(e => e.TopicId);
            entity.HasIndex(e => e.TopicCode).IsUnique();
            entity.HasIndex(e => e.TopicName).IsUnique();
            entity.Property(e => e.TopicCode).HasMaxLength(50).IsRequired();
            entity.Property(e => e.TopicName).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<CourseTopic>(entity =>
        {
            entity.ToTable("Academic_CourseTopics");
            entity.HasKey(e => e.CourseTopicId);
            entity.HasIndex(e => new { e.CourseNodeId, e.TopicId }).IsUnique();
            entity.Property(e => e.IsCore).HasDefaultValue(true);
            entity.Property(e => e.AssignedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.CourseNode)
                  .WithMany(c => c.CourseTopics)
                  .HasForeignKey(e => e.CourseNodeId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Topic)
                  .WithMany(t => t.CourseTopics)
                  .HasForeignKey(e => e.TopicId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
