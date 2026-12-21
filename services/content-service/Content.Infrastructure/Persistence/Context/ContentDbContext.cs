using Microsoft.EntityFrameworkCore;
using Content.Domain.Entities;

namespace Content.Infrastructure.Persistence.Context;

// DbContext chính của Content Service, kế thừa IntegrationDbContext để hỗ trợ Outbox/Messaging.
public class ContentDbContext : FHub.Messaging.IntegrationDbContext
{
    // Khởi tạo DbContext với schema mặc định là "Content"
    public ContentDbContext(DbContextOptions<ContentDbContext> options) : base(options, "Content")
    {
    }

    public DbSet<StudyMaterial> StudyMaterials => Set<StudyMaterial>();
    public DbSet<StudyMaterialFile> StudyMaterialFiles => Set<StudyMaterialFile>();
    public DbSet<Article> Articles => Set<Article>();
    public DbSet<Series> Series => Set<Series>();
    public DbSet<SeriesItem> SeriesItems => Set<SeriesItem>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Workflow> Workflows => Set<Workflow>();
    public DbSet<WorkflowStep> WorkflowSteps => Set<WorkflowStep>();
    public DbSet<ContentTag> ContentTags => Set<ContentTag>();
    public DbSet<CourseReview> CourseReviews => Set<CourseReview>();
    public DbSet<Answer> Answers => Set<Answer>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<ContentModeration> ContentModerations => Set<ContentModeration>();

    // Cấu hình ánh xạ bảng, khóa chính, chỉ mục và quan hệ cho toàn bộ entity thuộc schema Content
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("Content");

        // Cấu hình bảng StudyMaterials (tài liệu học tập)
        modelBuilder.Entity<StudyMaterial>(entity =>
        {
            entity.ToTable("StudyMaterials");
            entity.HasKey(e => e.StudyMaterialId);

            entity.Property(e => e.UploaderUserId).IsRequired();
            entity.Property(e => e.CourseId);
            entity.Property(e => e.Title).HasMaxLength(300).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.MaterialType).HasMaxLength(30).IsRequired();
            entity.Property(e => e.FileName).HasMaxLength(255);
            entity.Property(e => e.StorageObjectKey).HasMaxLength(1000);
            entity.Property(e => e.ExternalUrl).HasMaxLength(1000);
            entity.Property(e => e.MimeType).HasMaxLength(100);
            entity.Property(e => e.IsPinned).HasDefaultValue(false);
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("PUBLISHED").IsRequired();
            entity.Property(e => e.DownloadCount).HasDefaultValue(0);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.DeletedAt).HasColumnType("timestamp without time zone");

            entity.Ignore(e => e.CourseNodeId);
        });

        // Cấu hình bảng StudyMaterialFiles (danh sách tệp đính kèm của tài liệu)
        modelBuilder.Entity<StudyMaterialFile>(entity =>
        {
            entity.ToTable("StudyMaterialFiles");
            entity.HasKey(e => e.StudyMaterialFileId);

            entity.Property(e => e.StudyMaterialId).IsRequired();
            entity.Property(e => e.FileName).HasMaxLength(255).IsRequired();
            entity.Property(e => e.StorageObjectKey).HasMaxLength(1000).IsRequired();
            entity.Property(e => e.MimeType).HasMaxLength(100);
            entity.Property(e => e.FileSizeBytes).IsRequired();
            entity.Property(e => e.DisplayOrder).HasDefaultValue(0);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(e => e.StudyMaterialId).HasDatabaseName("ix_studymaterialfiles_studymaterialid");

            entity.HasOne(e => e.StudyMaterial)
                  .WithMany(m => m.Files)
                  .HasForeignKey(e => e.StudyMaterialId)
                  .OnDelete(DeleteBehavior.Cascade)
                  .HasConstraintName("fk_studymaterialfiles_studymaterials");
        });

        // Cấu hình bảng Articles (bài viết, tin tức, bài chia sẻ) kèm RowVersion chống xung đột
        modelBuilder.Entity<Article>(entity =>
        {
            entity.ToTable("Articles");
            entity.HasKey(e => e.ArticleId);
            entity.Property(e => e.Version).IsRowVersion();

            entity.Property(e => e.AuthorUserId);
            entity.Property(e => e.AuthorStaffId);
            entity.Property(e => e.Title).HasMaxLength(300).IsRequired();
            entity.Property(e => e.Summary).HasMaxLength(1000);
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.CoverImageUrl).HasMaxLength(1000);
            entity.Property(e => e.ArticleType).HasMaxLength(30).HasDefaultValue("ARTICLE").IsRequired();
            entity.Property(e => e.AreCommentsLocked).HasDefaultValue(false);
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("DRAFT").IsRequired();
            entity.Property(e => e.PublishedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.DeletedAt).HasColumnType("timestamp without time zone");
        });

        // Cấu hình bảng Series (chuỗi bài viết)
        modelBuilder.Entity<Series>(entity =>
        {
            entity.ToTable("Series");
            entity.HasKey(e => e.SeriesId);

            entity.Property(e => e.Title).HasMaxLength(300).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.CoverImageUrl).HasMaxLength(1000);
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("DRAFT").IsRequired();
            entity.Property(e => e.PublishedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.DeletedAt).HasColumnType("timestamp without time zone");
        });

        // Cấu hình bảng SeriesItems (các mục trong chuỗi nội dung, đảm bảo thứ tự duy nhất)
        modelBuilder.Entity<SeriesItem>(entity =>
        {
            entity.ToTable("SeriesItems");
            entity.HasKey(e => e.SeriesItemId);
            entity.HasIndex(e => new { e.SeriesId, e.Position }, "uq_seriesitems_seriesid_position").IsUnique();

            entity.Property(e => e.AddedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.Series)
                  .WithMany(s => s.SeriesItems)
                  .HasForeignKey(e => e.SeriesId)
                  .HasConstraintName("fk_seriesitems_series");

            entity.HasOne(e => e.Article)
                  .WithMany(a => a.SeriesItems)
                  .HasForeignKey(e => e.ArticleId)
                  .HasConstraintName("fk_seriesitems_articles");

            entity.HasOne(e => e.Workflow)
                  .WithMany(w => w.SeriesItems)
                  .HasForeignKey(e => e.WorkflowId)
                  .HasConstraintName("fk_seriesitems_workflows");

            entity.HasOne(e => e.Question)
                  .WithMany(q => q.SeriesItems)
                  .HasForeignKey(e => e.QuestionId)
                  .HasConstraintName("fk_seriesitems_questions");
        });

        // Cấu hình bảng Questions (câu hỏi Q&A và liên kết tới câu trả lời hay nhất)
        modelBuilder.Entity<Question>(entity =>
        {
            entity.ToTable("Questions");
            entity.HasKey(e => e.QuestionId);

            entity.Property(e => e.AuthorUserId).IsRequired();
            entity.Property(e => e.CourseId);
            entity.Property(e => e.Title).HasMaxLength(300).IsRequired();
            entity.Property(e => e.Body).IsRequired();
            entity.Property(e => e.IsAnonymous).HasDefaultValue(false);
            entity.Property(e => e.IsPinned).HasDefaultValue(false);
            entity.Property(e => e.AreCommentsLocked).HasDefaultValue(false);
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("OPEN").IsRequired();
            entity.Property(e => e.ViewCount).HasDefaultValue(0);
            entity.Property(e => e.ResolvedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.DeletedAt).HasColumnType("timestamp without time zone");

            entity.Ignore(e => e.CourseNodeId);

            entity.HasOne(q => q.BestAnswer)
                  .WithMany()
                  .HasForeignKey(q => q.BestAnswerId)
                  .HasConstraintName("fk_questions_bestanswer");
        });

        // Cấu hình bảng Workflows (quy trình học tập)
        modelBuilder.Entity<Workflow>(entity =>
        {
            entity.ToTable("Workflows");
            entity.HasKey(e => e.WorkflowId);

            entity.Property(e => e.AuthorUserId).IsRequired();
            entity.Property(e => e.CourseId);
            entity.Property(e => e.Title).HasMaxLength(300).IsRequired();
            entity.Property(e => e.Summary).HasMaxLength(1000);
            entity.Property(e => e.IsPinned).HasDefaultValue(false);
            entity.Property(e => e.AreCommentsLocked).HasDefaultValue(false);
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("DRAFT").IsRequired();
            entity.Property(e => e.PublishedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.DeletedAt).HasColumnType("timestamp without time zone");

            entity.Ignore(e => e.CourseNodeId);
        });

        // Cấu hình bảng WorkflowSteps (các bước trong quy trình, duy nhất theo StepNumber)
        modelBuilder.Entity<WorkflowStep>(entity =>
        {
            entity.ToTable("WorkflowSteps");
            entity.HasKey(e => e.WorkflowStepId);
            entity.HasIndex(e => new { e.WorkflowId, e.StepNumber }, "uq_workflowsteps_workflowid_stepnumber").IsUnique();

            entity.Property(e => e.Title).HasMaxLength(300).IsRequired();
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.MediaUrl).HasMaxLength(1000);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.Workflow)
                  .WithMany(w => w.WorkflowSteps)
                  .HasForeignKey(e => e.WorkflowId)
                  .HasConstraintName("fk_workflowsteps_workflows");
        });

        // Cấu hình bảng ContentTags (liên kết thẻ ngữ nghĩa tới các loại nội dung)
        modelBuilder.Entity<ContentTag>(entity =>
        {
            entity.ToTable("ContentTags");
            entity.HasKey(e => e.ContentTagId);

            entity.Property(e => e.AssignedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.StudyMaterial)
                  .WithMany(sm => sm.ContentTags)
                  .HasForeignKey(e => e.StudyMaterialId)
                  .HasConstraintName("fk_contenttags_studymaterials");

            entity.HasOne(e => e.CourseReview)
                  .WithMany(cr => cr.ContentTags)
                  .HasForeignKey(e => e.CourseReviewId)
                  .HasConstraintName("fk_contenttags_coursereviews");

            entity.HasOne(e => e.Article)
                  .WithMany(a => a.ContentTags)
                  .HasForeignKey(e => e.ArticleId)
                  .HasConstraintName("fk_contenttags_articles");

            entity.HasOne(e => e.Workflow)
                  .WithMany(w => w.ContentTags)
                  .HasForeignKey(e => e.WorkflowId)
                  .HasConstraintName("fk_contenttags_workflows");

            entity.HasOne(e => e.Question)
                  .WithMany(q => q.ContentTags)
                  .HasForeignKey(e => e.QuestionId)
                  .HasConstraintName("fk_contenttags_questions");
        });

        // Cấu hình bảng CourseReviews (đánh giá môn học, mỗi tác giả/môn/học kỳ là duy nhất)
        modelBuilder.Entity<CourseReview>(entity =>
        {
            entity.ToTable("CourseReviews");
            entity.HasKey(e => e.CourseReviewId);
            entity.HasIndex(e => new { e.AuthorUserId, e.CourseId, e.SemesterCode, e.AcademicYear }, "uq_coursereviews_author_course_term").IsUnique();

            entity.Property(e => e.AuthorUserId).IsRequired();
            entity.Property(e => e.CourseId).IsRequired();
            entity.Property(e => e.SemesterCode).HasMaxLength(20).IsRequired();
            entity.Property(e => e.WorkloadHoursPerWeek).HasColumnType("decimal(4,1)");
            entity.Property(e => e.IsAnonymous).HasDefaultValue(false);
            entity.Property(e => e.IsPinned).HasDefaultValue(false);
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("PUBLISHED").IsRequired();
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.DeletedAt).HasColumnType("timestamp without time zone");

            entity.Ignore(e => e.CourseNodeId);
        });

        // Cấu hình bảng Answers (câu trả lời cho câu hỏi)
        modelBuilder.Entity<Answer>(entity =>
        {
            entity.ToTable("Answers");
            entity.HasKey(e => e.AnswerId);

            entity.Property(e => e.Body).IsRequired();
            entity.Property(e => e.IsAnonymous).HasDefaultValue(false);
            entity.Property(e => e.IsModeratorVerified).HasDefaultValue(false);
            entity.Property(e => e.VerifiedByStaffId);
            entity.Property(e => e.VerifiedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("PUBLISHED").IsRequired();
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.DeletedAt).HasColumnType("timestamp without time zone");

            entity.HasOne(a => a.Question)
                  .WithMany(q => q.Answers)
                  .HasForeignKey(a => a.QuestionId)
                  .HasConstraintName("fk_answers_questions");
        });

        // Cấu hình bảng Comments (bình luận đa hình cho workflow, bài viết, câu hỏi, câu trả lời)
        modelBuilder.Entity<Comment>(entity =>
        {
            entity.ToTable("Comments");
            entity.HasKey(e => e.CommentId);

            entity.Property(e => e.Body).HasMaxLength(2000).IsRequired();
            entity.Property(e => e.IsAnonymous).HasDefaultValue(false);
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("PUBLISHED").IsRequired();
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.DeletedAt).HasColumnType("timestamp without time zone");

            entity.HasOne(e => e.Workflow)
                  .WithMany(w => w.Comments)
                  .HasForeignKey(e => e.WorkflowId)
                  .HasConstraintName("fk_comments_workflows");

            entity.HasOne(e => e.Article)
                  .WithMany(a => a.Comments)
                  .HasForeignKey(e => e.ArticleId)
                  .HasConstraintName("fk_comments_articles");

            entity.HasOne(e => e.Answer)
                  .WithMany(a => a.Comments)
                  .HasForeignKey(e => e.AnswerId)
                  .HasConstraintName("fk_comments_answers");

            entity.HasOne(e => e.Question)
                  .WithMany(q => q.Comments)
                  .HasForeignKey(e => e.QuestionId)
                  .HasConstraintName("fk_comments_questions");

        // Cấu hình bảng ContentModerations (hàng đợi và lịch sử kiểm duyệt nội dung)
        modelBuilder.Entity<ContentModeration>(entity =>
        {
            entity.ToTable("ContentModerations", "Content");
            entity.HasKey(e => e.ContentModerationId);
            entity.Property(e => e.TargetType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.TargetId).IsRequired();
            entity.Property(e => e.AuthorUserId).IsRequired();
            entity.Property(e => e.TargetTitle).HasMaxLength(500).IsRequired();
            entity.Property(e => e.TargetContentExcerpt).HasColumnType("text");
            entity.Property(e => e.Status).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Severity).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Categories).HasMaxLength(500);
            entity.Property(e => e.ViolationReason).HasMaxLength(2000);
            entity.Property(e => e.FastScanMatch).HasMaxLength(500);
            entity.Property(e => e.AppealReason).HasMaxLength(2000);
            entity.Property(e => e.ReviewerNote).HasMaxLength(2000);
            entity.Property(e => e.ReviewerDecision).HasMaxLength(50);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.QuarantinedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.CanAppealUntil).HasColumnType("timestamp without time zone");
            entity.Property(e => e.AppealedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.ReviewedAt).HasColumnType("timestamp without time zone");
            entity.HasIndex(e => new { e.TargetType, e.TargetId });
            entity.HasIndex(e => e.AuthorUserId);
            entity.HasIndex(e => e.Status);
        });

                    entity.HasOne(e => e.ParentComment)
                  .WithMany(c => c.Replies)
                  .HasForeignKey(e => e.ParentCommentId)
                  .HasConstraintName("fk_comments_parent");
        });
    }
}
