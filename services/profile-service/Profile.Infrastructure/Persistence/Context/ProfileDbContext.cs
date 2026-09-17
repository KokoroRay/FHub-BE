using Microsoft.EntityFrameworkCore;
using Profile.Domain.Entities;

namespace Profile.Infrastructure.Persistence.Context;

public class ProfileDbContext : DbContext
{
    public ProfileDbContext(DbContextOptions<ProfileDbContext> options) : base(options)
    {
    }

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<UserBlock> UserBlocks => Set<UserBlock>();
    public DbSet<MentorshipRequest> MentorshipRequests => Set<MentorshipRequest>();
    public DbSet<ProfileTag> ProfileTags => Set<ProfileTag>();
    public DbSet<MutedTag> MutedTags => Set<MutedTag>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("profile_service");

        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.ToTable("UserProfiles");
            entity.HasKey(e => e.UserProfileId);
            entity.HasIndex(e => e.UserId).IsUnique();
            entity.Property(e => e.DisplayName).HasMaxLength(255).IsRequired();
            entity.Property(e => e.AvatarUrl).HasMaxLength(500);
            entity.Property(e => e.Bio).HasMaxLength(1000);
            entity.Property(e => e.StudentCode).HasMaxLength(50);
            entity.Property(e => e.PreferredLanguage).HasMaxLength(10).HasDefaultValue("vi");
            entity.Property(e => e.TimeZone).HasMaxLength(50).HasDefaultValue("Asia/Ho_Chi_Minh");
            entity.Property(e => e.ProfileVisibility).HasMaxLength(20).HasDefaultValue("Public");
            entity.Property(e => e.DiscoverableBySearch).HasDefaultValue(true);
            entity.Property(e => e.ShowOnlineStatus).HasDefaultValue(true);
            entity.Property(e => e.ShowStudentCode).HasDefaultValue(false);
            entity.Property(e => e.ShowCampus).HasDefaultValue(true);
            entity.Property(e => e.ShowMajor).HasDefaultValue(true);
            entity.Property(e => e.ShowEnrollmentYear).HasDefaultValue(true);
            entity.Property(e => e.ShowGraduationYear).HasDefaultValue(true);
            entity.Property(e => e.WhoCanMessage).HasMaxLength(20).HasDefaultValue("Everyone");
            entity.Property(e => e.WhoCanSendMentorshipRequest).HasMaxLength(20).HasDefaultValue("Everyone");
            entity.Property(e => e.WhoCanTagMe).HasMaxLength(20).HasDefaultValue("Everyone");
            entity.Property(e => e.WhoCanMentionMe).HasMaxLength(20).HasDefaultValue("Everyone");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<UserBlock>(entity =>
        {
            entity.ToTable("UserBlocks");
            entity.HasKey(e => e.UserBlockId);
            entity.HasIndex(e => new { e.BlockerProfileId, e.BlockedProfileId }).IsUnique();
            entity.Property(e => e.BlockedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.BlockerProfile)
                  .WithMany(p => p.BlockedUsers)
                  .HasForeignKey(e => e.BlockerProfileId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.BlockedProfile)
                  .WithMany(p => p.BlockedByUsers)
                  .HasForeignKey(e => e.BlockedProfileId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MentorshipRequest>(entity =>
        {
            entity.ToTable("MentorshipRequests");
            entity.HasKey(e => e.MentorshipRequestId);
            entity.Property(e => e.Message).HasMaxLength(1000);
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("Pending");
            entity.Property(e => e.RequestedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.SenderProfile)
                  .WithMany(p => p.SentMentorshipRequests)
                  .HasForeignKey(e => e.SenderProfileId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ReceiverProfile)
                  .WithMany(p => p.ReceivedMentorshipRequests)
                  .HasForeignKey(e => e.ReceiverProfileId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProfileTag>(entity =>
        {
            entity.ToTable("Tags");
            entity.HasKey(e => e.TagId);
            entity.HasIndex(e => e.TagName).IsUnique();
            entity.Property(e => e.TagName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<MutedTag>(entity =>
        {
            entity.ToTable("MutedTags");
            entity.HasKey(e => e.MutedTagId);
            entity.HasIndex(e => new { e.UserProfileId, e.TagId }).IsUnique();
            entity.Property(e => e.MutedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.UserProfile)
                  .WithMany(p => p.MutedTags)
                  .HasForeignKey(e => e.UserProfileId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Tag)
                  .WithMany(t => t.MutedTags)
                  .HasForeignKey(e => e.TagId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
