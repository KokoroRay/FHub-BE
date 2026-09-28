using Microsoft.EntityFrameworkCore;
using Governance.Domain.Entities;

namespace Governance.Infrastructure.Persistence.Context;

public class GovernanceDbContext : DbContext
{
    public GovernanceDbContext(DbContextOptions<GovernanceDbContext> options) : base(options)
    {
    }

    public DbSet<GovernanceAccount> GovernanceAccounts => Set<GovernanceAccount>();
    public DbSet<ContentReport> ContentReports => Set<ContentReport>();
    public DbSet<ManualVerificationRequest> ManualVerificationRequests => Set<ManualVerificationRequest>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<SupportTicketMessage> SupportTicketMessages => Set<SupportTicketMessage>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<GovernanceAction> GovernanceActions => Set<GovernanceAction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("Governance");

        modelBuilder.Entity<GovernanceAccount>(entity =>
        {
            entity.ToTable("GovernanceAccounts");
            entity.HasKey(e => e.GovernanceAccountId);
            entity.Property(e => e.GovernanceAccountId).UseIdentityByDefaultColumn();
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.GovernanceRole).HasMaxLength(50).IsRequired().HasDefaultValue("USER");
            entity.Property(e => e.IsActive).IsRequired().HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(e => e.UserId, "uq_governanceaccounts_userid").IsUnique();
        });

        modelBuilder.Entity<ContentReport>(entity =>
        {
            entity.ToTable("ContentReports");
            entity.HasKey(e => e.ContentReportId);
            entity.Property(e => e.ContentReportId).UseIdentityByDefaultColumn();
            entity.Property(e => e.ReporterAccountId).IsRequired();
            entity.Property(e => e.TargetType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.TargetId).IsRequired();
            entity.Property(e => e.ReasonCode).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.EvidenceUrl).HasMaxLength(1000);
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired().HasDefaultValue("PENDING");
            entity.Property(e => e.ResolutionNote).HasMaxLength(1000);
            entity.Property(e => e.SubmittedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.ReviewedAt).HasColumnType("timestamp without time zone");

            entity.HasOne(e => e.ReporterAccount)
                  .WithMany(a => a.SubmittedReports)
                  .HasForeignKey(e => e.ReporterAccountId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .HasConstraintName("fk_contentreports_reporter");

            entity.HasOne(e => e.ReviewerAccount)
                  .WithMany(a => a.ReviewedReports)
                  .HasForeignKey(e => e.ReviewerAccountId)
                  .HasConstraintName("fk_contentreports_reviewer");
        });

        modelBuilder.Entity<ManualVerificationRequest>(entity =>
        {
            entity.ToTable("ManualVerificationRequests");
            entity.HasKey(e => e.ManualVerificationRequestId);
            entity.Property(e => e.ManualVerificationRequestId).UseIdentityByDefaultColumn();
            entity.Property(e => e.RequesterAccountId).IsRequired();
            entity.Property(e => e.VerificationType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.StudentCode).HasMaxLength(30);
            entity.Property(e => e.EvidenceUrl).HasMaxLength(1000);
            entity.Property(e => e.RequestReason).HasMaxLength(1000);
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired().HasDefaultValue("PENDING");
            entity.Property(e => e.ReviewNote).HasMaxLength(1000);
            entity.Property(e => e.SubmittedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.ReviewedAt).HasColumnType("timestamp without time zone");

            entity.HasOne(e => e.RequesterAccount)
                  .WithMany(a => a.SubmittedVerificationRequests)
                  .HasForeignKey(e => e.RequesterAccountId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .HasConstraintName("fk_manualverification_requester");

            entity.HasOne(e => e.ReviewerAccount)
                  .WithMany(a => a.ReviewedVerificationRequests)
                  .HasForeignKey(e => e.ReviewerAccountId)
                  .HasConstraintName("fk_manualverification_reviewer");
        });

        modelBuilder.Entity<SupportTicket>(entity =>
        {
            entity.ToTable("SupportTickets");
            entity.HasKey(e => e.SupportTicketId);
            entity.Property(e => e.SupportTicketId).UseIdentityByDefaultColumn();
            entity.Property(e => e.SubmitterAccountId).IsRequired();
            entity.Property(e => e.TicketNumber).HasMaxLength(30).IsRequired();
            entity.Property(e => e.Subject).HasMaxLength(300).IsRequired();
            entity.Property(e => e.Category).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Description).HasColumnType("text").IsRequired();
            entity.Property(e => e.Priority).HasMaxLength(20).IsRequired().HasDefaultValue("NORMAL");
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired().HasDefaultValue("OPEN");
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.ResolvedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.ClosedAt).HasColumnType("timestamp without time zone");

            entity.HasIndex(e => e.TicketNumber, "uq_supporttickets_ticketnumber").IsUnique();

            entity.HasOne(e => e.SubmitterAccount)
                  .WithMany(a => a.SubmittedSupportTickets)
                  .HasForeignKey(e => e.SubmitterAccountId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .HasConstraintName("fk_supporttickets_submitter");

            entity.HasOne(e => e.HandlerAccount)
                  .WithMany(a => a.HandledSupportTickets)
                  .HasForeignKey(e => e.HandlerAccountId)
                  .HasConstraintName("fk_supporttickets_handler");
        });

        modelBuilder.Entity<SupportTicketMessage>(entity =>
        {
            entity.ToTable("SupportTicketMessages");
            entity.HasKey(e => e.SupportTicketMessageId);
            entity.Property(e => e.SupportTicketMessageId).UseIdentityByDefaultColumn();
            entity.Property(e => e.SupportTicketId).IsRequired();
            entity.Property(e => e.SenderAccountId).IsRequired();
            entity.Property(e => e.Body).HasColumnType("text").IsRequired();
            entity.Property(e => e.AttachmentUrl).HasMaxLength(1000);
            entity.Property(e => e.IsInternalNote).IsRequired().HasDefaultValue(false);
            entity.Property(e => e.SentAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.EditedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.DeletedAt).HasColumnType("timestamp without time zone");

            entity.HasOne(e => e.SupportTicket)
                  .WithMany(t => t.Messages)
                  .HasForeignKey(e => e.SupportTicketId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .HasConstraintName("fk_supportticketmessages_ticket");

            entity.HasOne(e => e.SenderAccount)
                  .WithMany(a => a.SentSupportTicketMessages)
                  .HasForeignKey(e => e.SenderAccountId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .HasConstraintName("fk_supportticketmessages_sender");
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");
            entity.HasKey(e => e.AuditLogId);
            entity.Property(e => e.AuditLogId).UseIdentityByDefaultColumn();
            entity.Property(e => e.ActionType).HasMaxLength(100).IsRequired();
            entity.Property(e => e.EntityType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.OldValues).HasColumnType("text");
            entity.Property(e => e.NewValues).HasColumnType("text");
            entity.Property(e => e.IpAddress).HasMaxLength(45);
            entity.Property(e => e.UserAgent).HasMaxLength(1000);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.ActorAccount)
                  .WithMany(a => a.AuditLogs)
                  .HasForeignKey(e => e.ActorAccountId)
                  .HasConstraintName("fk_auditlogs_actor");
        });

        modelBuilder.Entity<GovernanceAction>(entity =>
        {
            entity.ToTable("GovernanceActions");
            entity.HasKey(e => e.GovernanceActionId);
            entity.Property(e => e.GovernanceActionId).UseIdentityByDefaultColumn();
            entity.Property(e => e.PerformedByAccountId).IsRequired();
            entity.Property(e => e.TargetType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.ActionType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Reason).HasMaxLength(1000).IsRequired();
            entity.Property(e => e.StartsAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.ExpiresAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.RevertedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.ContentReport)
                  .WithMany(r => r.GovernanceActions)
                  .HasForeignKey(e => e.ContentReportId)
                  .HasConstraintName("fk_governanceactions_report");

            entity.HasOne(e => e.PerformedByAccount)
                  .WithMany(a => a.PerformedGovernanceActions)
                  .HasForeignKey(e => e.PerformedByAccountId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .HasConstraintName("fk_governanceactions_performer");

            entity.HasOne(e => e.TargetAccount)
                  .WithMany(a => a.TargetedGovernanceActions)
                  .HasForeignKey(e => e.TargetAccountId)
                  .HasConstraintName("fk_governanceactions_target");
        });
    }
}
