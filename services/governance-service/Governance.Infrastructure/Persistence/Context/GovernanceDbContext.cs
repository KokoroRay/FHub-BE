using Microsoft.EntityFrameworkCore;
using Governance.Domain.Entities;

namespace Governance.Infrastructure.Persistence.Context;

public class GovernanceDbContext : DbContext
{
    public GovernanceDbContext(DbContextOptions<GovernanceDbContext> options) : base(options)
    {
    }

    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<TicketReply> TicketReplies => Set<TicketReply>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<ModerationRecord> ModerationRecords => Set<ModerationRecord>();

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
    }
}
