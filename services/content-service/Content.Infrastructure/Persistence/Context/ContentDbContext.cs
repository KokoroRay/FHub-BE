using Microsoft.EntityFrameworkCore;
using Content.Domain.Entities;

namespace Content.Infrastructure.Persistence.Context;

public class ContentDbContext : DbContext
{
    public ContentDbContext(DbContextOptions<ContentDbContext> options) : base(options)
    {
    }

    public DbSet<CourseNode> CourseNodes => Set<CourseNode>();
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

        modelBuilder.Entity<CourseNode>(entity =>
        {
            entity.ToTable("CourseNode", "content_service");
            entity.HasKey(e => e.CourseNodeId);
            entity.Property(e => e.CourseCode).HasMaxLength(50).IsRequired();
            entity.Property(e => e.CourseName).HasMaxLength(255).IsRequired();
        });

        modelBuilder.Entity<Question>(entity =>
        {
            entity.ToTable("Question", "content_service");
            entity.HasKey(e => e.QuestionId);
            entity.Property(e => e.Title).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");

            entity.HasOne(e => e.CourseNode)
                  .WithMany()
                  .HasForeignKey(e => e.CourseNodeId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.ToTable("Comment", "content_service");
            entity.HasKey(e => e.CommentId);
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");

            entity.HasOne(e => e.Question)
                  .WithMany()
                  .HasForeignKey(e => e.QuestionId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Answer>(entity =>
        {
            entity.ToTable("Answer", "content_service");
            entity.HasKey(e => e.AnswerId);
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.IsAccepted).HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");

            entity.HasOne(e => e.Question)
                  .WithMany()
                  .HasForeignKey(e => e.QuestionId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Comment)
                  .WithMany()
                  .HasForeignKey(e => e.CommentId)
                  .OnDelete(DeleteBehavior.Cascade)
                  .IsRequired(false);
        });

        modelBuilder.Entity<CourseEvaluation>(entity =>
        {
            entity.ToTable("CourseEvaluation", "content_service");
            entity.HasKey(e => e.CourseEvaluationId);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");

            entity.HasOne(e => e.CourseNode)
                  .WithMany()
                  .HasForeignKey(e => e.CourseNodeId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Workflow>(entity =>
        {
            entity.ToTable("Workflow", "content_service");
            entity.HasKey(e => e.WorkflowId);
            entity.Property(e => e.Title).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");

            entity.HasOne(e => e.CourseNode)
                  .WithMany()
                  .HasForeignKey(e => e.CourseNodeId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StudyMaterial>(entity =>
        {
            entity.ToTable("StudyMaterial", "content_service");
            entity.HasKey(e => e.StudyMaterialId);
            entity.Property(e => e.Title).HasMaxLength(255).IsRequired();
            entity.Property(e => e.FileUrl).HasMaxLength(500).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");

            entity.HasOne(e => e.CourseNode)
                  .WithMany()
                  .HasForeignKey(e => e.CourseNodeId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Article>(entity =>
        {
            entity.ToTable("Article", "content_service");
            entity.HasKey(e => e.ArticleId);
            entity.Property(e => e.Title).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");

            entity.HasOne(e => e.CourseNode)
                  .WithMany()
                  .HasForeignKey(e => e.CourseNodeId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
