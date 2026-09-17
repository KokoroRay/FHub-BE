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
    public DbSet<ModerationRecord> ModerationRecords => Set<ModerationRecord>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<UserSanction> UserSanctions => Set<UserSanction>();
    public DbSet<AccountVerificationRequest> AccountVerificationRequests => Set<AccountVerificationRequest>();
    public DbSet<SystemAlert> SystemAlerts => Set<SystemAlert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("governance_service");

        modelBuilder.Entity<SupportTicket>(entity =>
        {
            entity.ToTable("Governance_SupportTicket");
            entity.HasKey(e => e.SupportTicketId);
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).IsRequired();
            entity.Property(e => e.Category).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("OPEN");
            entity.Property(e => e.Priority).HasMaxLength(20).HasDefaultValue("MEDIUM");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<TicketReply>(entity =>
        {
            entity.ToTable("Governance_TicketReply");
            entity.HasKey(e => e.TicketReplyId);
            entity.Property(e => e.IsStaffReply).HasDefaultValue(false);
            entity.Property(e => e.Message).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.SupportTicket)
                  .WithMany(s => s.TicketReplies)
                  .HasForeignKey(e => e.SupportTicketId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ModerationRecord>(entity =>
        {
            entity.ToTable("Governance_ModerationRecord");
            entity.HasKey(e => e.ModerationRecordId);
            entity.Property(e => e.TargetType).HasMaxLength(30).IsRequired();
            entity.Property(e => e.ActionTaken).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Reason).HasMaxLength(500).IsRequired();
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.SupportTicket)
                  .WithMany(s => s.ModerationRecords)
                  .HasForeignKey(e => e.SupportTicketId)
                  .OnDelete(DeleteBehavior.Cascade)
                  .IsRequired(false);
        });

        modelBuilder.Entity<Report>(entity =>
        {
            entity.ToTable("Governance_Report");
            entity.HasKey(e => e.ReportId);
            entity.Property(e => e.TargetType).HasMaxLength(30).IsRequired();
            entity.Property(e => e.ReasonCategory).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Details).HasMaxLength(500);
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("PENDING");
            entity.Property(e => e.ReviewNote).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.ModerationRecord)
                  .WithMany(m => m.Reports)
                  .HasForeignKey(e => e.ModerationRecordId)
                  .OnDelete(DeleteBehavior.Cascade)
                  .IsRequired(false);
        });

        modelBuilder.Entity<UserSanction>(entity =>
        {
            entity.ToTable("Governance_UserSanction");
            entity.HasKey(e => e.UserSanctionId);
            entity.Property(e => e.SanctionType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Reason).HasMaxLength(500).IsRequired();
            entity.Property(e => e.RevokeReason).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.Report)
                  .WithMany()
                  .HasForeignKey(e => e.ReportId)
                  .OnDelete(DeleteBehavior.SetNull)
                  .IsRequired(false);
        });

        modelBuilder.Entity<AccountVerificationRequest>(entity =>
        {
            entity.ToTable("Governance_AccountVerificationRequest");
            entity.HasKey(e => e.VerificationRequestId);
            entity.Property(e => e.TargetRole).HasMaxLength(50).IsRequired();
            entity.Property(e => e.FullName).HasMaxLength(200).IsRequired();
            entity.Property(e => e.PersonalEmail).HasMaxLength(256);
            entity.Property(e => e.StudentCode).HasMaxLength(50);
            entity.Property(e => e.EvidenceUrl).HasMaxLength(500).IsRequired();
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("Pending");
            entity.Property(e => e.ReviewerNotes).HasMaxLength(1000);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<SystemAlert>(entity =>
        {
            entity.ToTable("Governance_SystemAlert");
            entity.HasKey(e => e.SystemAlertId);
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Message).IsRequired();
            entity.Property(e => e.Severity).HasMaxLength(30).HasDefaultValue("Info");
            entity.Property(e => e.BannerColor).HasMaxLength(30).HasDefaultValue("Yellow");
            entity.Property(e => e.TargetAudience).HasMaxLength(50).HasDefaultValue("All");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });
    }
}
