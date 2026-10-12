using Microsoft.EntityFrameworkCore;
using Taxonomy.Domain.Entities;

namespace Taxonomy.Infrastructure.Persistence.Context;

public class TaxonomyDbContext : DbContext
{
    public TaxonomyDbContext(DbContextOptions<TaxonomyDbContext> options) : base(options)
    {
    }

    public DbSet<Campus> Campuses => Set<Campus>();
    public DbSet<Major> Majors => Set<Major>();
    public DbSet<CampusMajor> CampusMajors => Set<CampusMajor>();
    public DbSet<Curriculum> Curricula => Set<Curriculum>();
    public DbSet<CourseNode> CourseNodes => Set<CourseNode>();
    public DbSet<CurriculumCourse> CurriculumCourses => Set<CurriculumCourse>();
    public DbSet<SemanticTag> SemanticTags => Set<SemanticTag>();
    public DbSet<CourseNodeTag> CourseNodeTags => Set<CourseNodeTag>();
    public DbSet<CourseNodeFollower> CourseNodeFollowers => Set<CourseNodeFollower>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("Taxonomy");

        modelBuilder.Entity<Campus>(entity =>
        {
            entity.ToTable("Campuses");
            entity.HasKey(e => e.CampusId);
            entity.HasIndex(e => e.CampusCode, "uq_campuses_campuscode").IsUnique();

            entity.Property(e => e.CampusCode).HasMaxLength(20).IsRequired();
            entity.Property(e => e.CampusName).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Address).HasMaxLength(500);
            entity.Property(e => e.City).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedByStaffId);
            entity.Property(e => e.UpdatedByStaffId);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<Major>(entity =>
        {
            entity.ToTable("Majors");
            entity.HasKey(e => e.MajorId);
            entity.HasIndex(e => e.MajorCode, "uq_majors_majorcode").IsUnique();

            entity.Property(e => e.MajorCode).HasMaxLength(30).IsRequired();
            entity.Property(e => e.MajorName).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedByStaffId);
            entity.Property(e => e.UpdatedByStaffId);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<CampusMajor>(entity =>
        {
            entity.ToTable("CampusMajors");
            entity.HasKey(e => e.CampusMajorId);
            entity.HasIndex(e => new { e.CampusId, e.MajorId }, "uq_campusmajors_campusid_majorid").IsUnique();

            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.Campus)
                  .WithMany(c => c.CampusMajors)
                  .HasForeignKey(e => e.CampusId)
                  .HasConstraintName("fk_campusmajors_campuses");

            entity.HasOne(e => e.Major)
                  .WithMany(m => m.CampusMajors)
                  .HasForeignKey(e => e.MajorId)
                  .HasConstraintName("fk_campusmajors_majors");
        });

        modelBuilder.Entity<Curriculum>(entity =>
        {
            entity.ToTable("Curricula");
            entity.HasKey(e => e.CurriculumId);
            entity.HasIndex(e => new { e.MajorId, e.CurriculumCode }, "uq_curricula_majorid_curriculumcode").IsUnique();

            entity.Property(e => e.CurriculumCode).HasMaxLength(50).IsRequired();
            entity.Property(e => e.CurriculumName).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.Major)
                  .WithMany(m => m.Curricula)
                  .HasForeignKey(e => e.MajorId)
                  .HasConstraintName("fk_curricula_majors");
        });

        modelBuilder.Entity<CourseNode>(entity =>
        {
            entity.ToTable("CourseNodes");
            entity.HasKey(e => e.CourseNodeId);
            entity.HasIndex(e => e.CourseCode, "uq_coursenodes_coursecode").IsUnique();

            entity.Property(e => e.CourseCode).HasMaxLength(30).IsRequired();
            entity.Property(e => e.CourseName).HasMaxLength(300).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.CreditCount);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedByStaffId);
            entity.Property(e => e.UpdatedByStaffId);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<CurriculumCourse>(entity =>
        {
            entity.ToTable("CurriculumCourses");
            entity.HasKey(e => e.CurriculumCourseId);
            entity.HasIndex(e => new { e.CurriculumId, e.CourseNodeId }, "uq_curriculumcourses_curriculumid_coursenodeid").IsUnique();

            entity.Property(e => e.IsRequired).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.Curriculum)
                  .WithMany(c => c.CurriculumCourses)
                  .HasForeignKey(e => e.CurriculumId)
                  .HasConstraintName("fk_curriculumcourses_curricula");

            entity.HasOne(e => e.CourseNode)
                  .WithMany(cn => cn.CurriculumCourses)
                  .HasForeignKey(e => e.CourseNodeId)
                  .HasConstraintName("fk_curriculumcourses_coursenodes");
        });

        modelBuilder.Entity<SemanticTag>(entity =>
        {
            entity.ToTable("SemanticTags");
            entity.HasKey(e => e.SemanticTagId);
            entity.HasIndex(e => e.NormalizedName, "uq_semantictags_normalizedname").IsUnique();

            entity.Property(e => e.TagName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.NormalizedName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsAiGenerated).HasDefaultValue(false);
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("ACTIVE").IsRequired();
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<CourseNodeTag>(entity =>
        {
            entity.ToTable("CourseNodeTags");
            entity.HasKey(e => e.CourseNodeTagId);
            entity.HasIndex(e => new { e.CourseNodeId, e.SemanticTagId }, "uq_coursenodetags_coursenodeid_semantictagid").IsUnique();

            entity.Property(e => e.AssignmentSource).HasMaxLength(30).HasDefaultValue("USER").IsRequired();
            entity.Property(e => e.AssignedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.CourseNode)
                  .WithMany(cn => cn.CourseNodeTags)
                  .HasForeignKey(e => e.CourseNodeId)
                  .HasConstraintName("fk_coursenodetags_coursenodes");

            entity.HasOne(e => e.SemanticTag)
                  .WithMany(st => st.CourseNodeTags)
                  .HasForeignKey(e => e.SemanticTagId)
                  .HasConstraintName("fk_coursenodetags_semantictags");
        });

        modelBuilder.Entity<CourseNodeFollower>(entity =>
        {
            entity.ToTable("CourseNodeFollowers");
            entity.HasKey(e => e.CourseNodeFollowerId);
            entity.HasIndex(e => new { e.CourseNodeId, e.UserId }, "uq_coursenodefollowers_coursenodeid_userid").IsUnique();

            entity.Property(e => e.FollowedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UnfollowedAt).HasColumnType("timestamp without time zone");

            entity.HasOne(e => e.CourseNode)
                  .WithMany(cn => cn.CourseNodeFollowers)
                  .HasForeignKey(e => e.CourseNodeId)
                  .HasConstraintName("fk_coursenodefollowers_coursenodes");
        });
    }
}
