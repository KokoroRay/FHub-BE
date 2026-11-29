using Microsoft.EntityFrameworkCore;
using Taxonomy.Domain.Entities;

namespace Taxonomy.Infrastructure.Persistence.Context;

// DbContext quản lý toàn bộ bảng dữ liệu của dịch vụ Taxonomy (kế thừa IntegrationDbContext hỗ trợ Outbox/Inbox)
public class TaxonomyDbContext : FHub.Messaging.IntegrationDbContext
{
    public TaxonomyDbContext(DbContextOptions<TaxonomyDbContext> options) : base(options, "Taxonomy")
    {
    }

    public DbSet<Campus> Campuses => Set<Campus>();
    public DbSet<Major> Majors => Set<Major>();
    public DbSet<CampusMajor> CampusMajors => Set<CampusMajor>();
    public DbSet<Specialization> Specializations => Set<Specialization>();
    public DbSet<Curriculum> Curricula => Set<Curriculum>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CurriculumCourse> CurriculumCourses => Set<CurriculumCourse>();
    public DbSet<SemanticTag> SemanticTags => Set<SemanticTag>();
    public DbSet<CourseTag> CourseTags => Set<CourseTag>();
    public DbSet<CourseFollower> CourseFollowers => Set<CourseFollower>();

    // Bí danh DbSet giữ tương thích ngược với tên gọi cũ CourseNode
    public DbSet<Course> CourseNodes => Courses;
    public DbSet<CourseTag> CourseNodeTags => CourseTags;
    public DbSet<CourseFollower> CourseNodeFollowers => CourseFollowers;

    // Cấu hình schema, bảng, khóa chính, chỉ mục duy nhất và khóa ngoại cho các thực thể
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("Taxonomy");

        // Cấu hình bảng Campuses (cơ sở đào tạo)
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

        // Cấu hình bảng Majors (ngành đào tạo)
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

            entity.Ignore(e => e.Curricula);
        });

        // Cấu hình bảng nối CampusMajors (quan hệ Cơ sở - Ngành học)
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

        // Cấu hình bảng Specializations (chuyên ngành trực thuộc Major)
        modelBuilder.Entity<Specialization>(entity =>
        {
            entity.ToTable("Specializations");
            entity.HasKey(e => e.SpecializationId);
            entity.HasIndex(e => new { e.MajorId, e.SpecializationCode }, "uq_specializations_majorid_specializationcode").IsUnique();

            entity.Property(e => e.SpecializationCode).HasMaxLength(30).IsRequired();
            entity.Property(e => e.SpecializationName).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedByStaffId);
            entity.Property(e => e.UpdatedByStaffId);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.Major)
                  .WithMany(m => m.Specializations)
                  .HasForeignKey(e => e.MajorId)
                  .HasConstraintName("fk_specializations_majors");
        });

        // Cấu hình bảng Curricula (khung chương trình đào tạo thuộc Specialization)
        modelBuilder.Entity<Curriculum>(entity =>
        {
            entity.ToTable("Curricula");
            entity.HasKey(e => e.CurriculumId);
            entity.HasIndex(e => new { e.SpecializationId, e.CurriculumCode }, "uq_curricula_specializationid_curriculumcode").IsUnique();

            entity.Property(e => e.SpecializationId).IsRequired();
            entity.Property(e => e.CurriculumCode).HasMaxLength(50).IsRequired();
            entity.Property(e => e.CurriculumName).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.EffectiveFromYear).IsRequired();
            entity.Property(e => e.EffectiveToYear);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Ignore(e => e.MajorId);

            entity.HasOne(e => e.Specialization)
                  .WithMany(s => s.Curricula)
                  .HasForeignKey(e => e.SpecializationId)
                  .HasConstraintName("fk_curricula_specializations");
        });

        // Cấu hình bảng Course (môn học)
        modelBuilder.Entity<Course>(entity =>
        {
            entity.ToTable("Course");
            entity.HasKey(e => e.CourseId);
            entity.HasIndex(e => e.CourseCode, "uq_course_coursecode").IsUnique();

            entity.Property(e => e.CourseCode).HasMaxLength(30).IsRequired();
            entity.Property(e => e.CourseName).HasMaxLength(300).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.CreditCount);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedByStaffId);
            entity.Property(e => e.UpdatedByStaffId);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Ignore(e => e.CourseNodeId);
            entity.Ignore(e => e.CourseNodeTags);
            entity.Ignore(e => e.CourseNodeFollowers);
        });

        // Cấu hình bảng CurriculumCourses (ánh xạ môn học vào học kỳ của khung chương trình)
        modelBuilder.Entity<CurriculumCourse>(entity =>
        {
            entity.ToTable("CurriculumCourses");
            entity.HasKey(e => e.CurriculumCourseId);
            entity.HasIndex(e => new { e.CurriculumId, e.CourseId }, "uq_curriculumcourses_curriculumid_courseid").IsUnique();

            entity.Property(e => e.CourseId).IsRequired();
            entity.Property(e => e.CurriculumId).IsRequired();
            entity.Property(e => e.SemesterNumber).IsRequired();
            entity.Property(e => e.IsRequired).HasDefaultValue(true);
            entity.Property(e => e.DisplayOrder);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Ignore(e => e.CourseNodeId);
            entity.Ignore(e => e.CourseNode);
            entity.Ignore(e => e.UpdatedAt);

            entity.HasOne(e => e.Curriculum)
                  .WithMany(c => c.CurriculumCourses)
                  .HasForeignKey(e => e.CurriculumId)
                  .HasConstraintName("fk_curriculumcourses_curricula");

            entity.HasOne(e => e.Course)
                  .WithMany(c => c.CurriculumCourses)
                  .HasForeignKey(e => e.CourseId)
                  .HasConstraintName("fk_curriculumcourses_course");
        });

        // Cấu hình bảng SemanticTags (thẻ ngữ nghĩa)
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

            entity.Ignore(e => e.CourseNodeTags);
        });

        // Cấu hình bảng CourseTags (liên kết môn học - thẻ ngữ nghĩa)
        modelBuilder.Entity<CourseTag>(entity =>
        {
            entity.ToTable("CourseTags");
            entity.HasKey(e => e.CourseTagId);
            entity.HasIndex(e => new { e.CourseId, e.SemanticTagId }, "uq_coursetags_courseid_semantictagid").IsUnique();

            entity.Property(e => e.SemanticTagId).IsRequired();
            entity.Property(e => e.CourseId).IsRequired();
            entity.Property(e => e.AssignedByUserId);
            entity.Property(e => e.AssignmentSource).HasMaxLength(30).HasDefaultValue("USER").IsRequired();
            entity.Property(e => e.AssignedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Ignore(e => e.CourseNodeTagId);
            entity.Ignore(e => e.CourseNodeId);
            entity.Ignore(e => e.CourseNode);

            entity.HasOne(e => e.Course)
                  .WithMany(c => c.CourseTags)
                  .HasForeignKey(e => e.CourseId)
                  .HasConstraintName("fk_coursetags_course");

            entity.HasOne(e => e.SemanticTag)
                  .WithMany(st => st.CourseTags)
                  .HasForeignKey(e => e.SemanticTagId)
                  .HasConstraintName("fk_coursetags_semantictags");
        });

        // Cấu hình bảng CourseFollowers (người dùng theo dõi môn học)
        modelBuilder.Entity<CourseFollower>(entity =>
        {
            entity.ToTable("CourseFollowers");
            entity.HasKey(e => e.CourseFollowerId);
            entity.HasIndex(e => new { e.CourseId, e.UserId }, "uq_coursefollowers_courseid_userid").IsUnique();

            entity.Property(e => e.CourseId).IsRequired();
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.FollowedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UnfollowedAt).HasColumnType("timestamp without time zone");

            entity.Ignore(e => e.CourseNodeFollowerId);
            entity.Ignore(e => e.CourseNodeId);
            entity.Ignore(e => e.CourseNode);

            entity.HasOne(e => e.Course)
                  .WithMany(c => c.CourseFollowers)
                  .HasForeignKey(e => e.CourseId)
                  .HasConstraintName("fk_coursefollowers_course");
        });
    }
}
