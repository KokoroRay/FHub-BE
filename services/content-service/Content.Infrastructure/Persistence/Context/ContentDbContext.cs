using Microsoft.EntityFrameworkCore;
using Content.Domain.Entities;

namespace Content.Infrastructure.Persistence.Context;

public class ContentDbContext : DbContext
{
    public ContentDbContext(DbContextOptions<ContentDbContext> options) : base(options)
    {
    }

    public DbSet<CourseContent> CourseContents => Set<CourseContent>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Answer> Answers => Set<Answer>();
    public DbSet<CourseEvaluation> CourseEvaluations => Set<CourseEvaluation>();
    public DbSet<Workflow> Workflows => Set<Workflow>();
    public DbSet<StudyMaterial> StudyMaterials => Set<StudyMaterial>();
    public DbSet<Article> Articles => Set<Article>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("content_service");

        modelBuilder.Entity<CourseContent>(entity =>
        {
            entity.ToTable("Content_CourseContent");
            entity.HasKey(e => e.CourseContentId);
            entity.HasIndex(e => e.CourseNodeId).IsUnique();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<Question>(entity =>
        {
            entity.ToTable("Content_Question");
            entity.HasKey(e => e.QuestionId);
            entity.Property(e => e.Title).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.CourseContent)
                  .WithMany(c => c.Questions)
                  .HasForeignKey(e => e.CourseContentId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.ToTable("Content_Comment");
            entity.HasKey(e => e.CommentId);
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.Question)
                  .WithMany(q => q.Comments)
                  .HasForeignKey(e => e.QuestionId)
                  .OnDelete(DeleteBehavior.Cascade)
                  .IsRequired(false);

            entity.HasOne(e => e.Answer)
                  .WithMany(a => a.Comments)
                  .HasForeignKey(e => e.AnswerId)
                  .OnDelete(DeleteBehavior.Cascade)
                  .IsRequired(false);
        });

        modelBuilder.Entity<Answer>(entity =>
        {
            entity.ToTable("Content_Answer");
            entity.HasKey(e => e.AnswerId);
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.IsAccepted).HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.Question)
                  .WithMany(q => q.Answers)
                  .HasForeignKey(e => e.QuestionId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CourseEvaluation>(entity =>
        {
            entity.ToTable("Content_CourseEvaluation");
            entity.HasKey(e => e.CourseEvaluationId);
            entity.HasIndex(e => new { e.CourseContentId, e.EvaluatorId }).IsUnique();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.CourseContent)
                  .WithMany(c => c.CourseEvaluations)
                  .HasForeignKey(e => e.CourseContentId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Workflow>(entity =>
        {
            entity.ToTable("Content_Workflow");
            entity.HasKey(e => e.WorkflowId);
            entity.Property(e => e.Title).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.CourseContent)
                  .WithMany(c => c.Workflows)
                  .HasForeignKey(e => e.CourseContentId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StudyMaterial>(entity =>
        {
            entity.ToTable("Content_StudyMaterial");
            entity.HasKey(e => e.StudyMaterialId);
            entity.Property(e => e.Title).HasMaxLength(255).IsRequired();
            entity.Property(e => e.MaterialType).HasMaxLength(30).IsRequired();
            entity.Property(e => e.FileUrl).HasMaxLength(500).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.CourseContent)
                  .WithMany(c => c.StudyMaterials)
                  .HasForeignKey(e => e.CourseContentId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Article>(entity =>
        {
            entity.ToTable("Content_Article");
            entity.HasKey(e => e.ArticleId);
            entity.Property(e => e.Title).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.CourseContent)
                  .WithMany(c => c.Articles)
                  .HasForeignKey(e => e.CourseContentId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
