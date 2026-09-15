using Microsoft.EntityFrameworkCore;
using Governance.Application.Interfaces;
using Governance.Domain.Entities;

namespace Governance.Infrastructure.Persistence.Context;

public class GovernanceDbContext : DbContext, IGovernanceDbContext
{
    public GovernanceDbContext(DbContextOptions<GovernanceDbContext> options) : base(options)
    {
    }

    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<TicketReply> TicketReplies => Set<TicketReply>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<ModerationRecord> ModerationRecords => Set<ModerationRecord>();
    public DbSet<UserSanction> UserSanctions => Set<UserSanction>();
    public DbSet<AccountVerificationRequest> AccountVerificationRequests => Set<AccountVerificationRequest>();
    public DbSet<SystemAlert> SystemAlerts => Set<SystemAlert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("governance_service");

        modelBuilder.Entity<SupportTicket>(entity =>
        {
            entity.ToTable("SupportTicket", "governance_service");
            entity.HasKey(e => e.SupportTicketId);
            entity.Property(e => e.Subject).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Description).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("Open");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");
        });

        modelBuilder.Entity<TicketReply>(entity =>
        {
            entity.ToTable("TicketReply", "governance_service");
            entity.HasKey(e => e.TicketReplyId);
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");

            entity.HasOne(e => e.SupportTicket)
                  .WithMany()
                  .HasForeignKey(e => e.SupportTicketId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Report>(entity =>
        {
            entity.ToTable("Report", "governance_service");
            entity.HasKey(e => e.ReportId);
            entity.Property(e => e.ContentType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Reason).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("Pending");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");
        });

        modelBuilder.Entity<ModerationRecord>(entity =>
        {
            entity.ToTable("ModerationRecord", "governance_service");
            entity.HasKey(e => e.ModerationRecordId);
            entity.Property(e => e.Action).HasMaxLength(50).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");

            entity.HasOne(e => e.Report)
                  .WithMany()
                  .HasForeignKey(e => e.ReportId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserSanction>(entity =>
        {
            entity.ToTable("UserSanctions", "governance_service");
            entity.HasKey(e => e.UserSanctionId);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => new { e.UserId, e.IsActive });
            entity.Property(e => e.SanctionType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Reason).HasMaxLength(500).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");

            entity.HasOne(e => e.Report)
                  .WithMany()
                  .HasForeignKey(e => e.ReportId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AccountVerificationRequest>(entity =>
        {
            entity.ToTable("AccountVerificationRequests", "governance_service");
            entity.HasKey(e => e.VerificationRequestId);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Status);
            entity.Property(e => e.TargetRole).HasMaxLength(50).IsRequired();
            entity.Property(e => e.FullName).HasMaxLength(255).IsRequired();
            entity.Property(e => e.EvidenceUrl).HasMaxLength(1000).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("Pending");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");
        });

        modelBuilder.Entity<SystemAlert>(entity =>
        {
            entity.ToTable("SystemAlerts", "governance_service");
            entity.HasKey(e => e.SystemAlertId);
            entity.HasIndex(e => e.IsActive);
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Message).HasMaxLength(2000).IsRequired();
            entity.Property(e => e.Severity).HasMaxLength(30).HasDefaultValue("Info");
            entity.Property(e => e.BannerColor).HasMaxLength(30).HasDefaultValue("Yellow");
            entity.Property(e => e.TargetAudience).HasMaxLength(50).HasDefaultValue("All");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");
        });
    }
}
