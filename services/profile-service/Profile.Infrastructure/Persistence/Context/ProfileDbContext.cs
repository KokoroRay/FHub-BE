using Microsoft.EntityFrameworkCore;
using Profile.Domain.Entities;

namespace Profile.Infrastructure.Persistence.Context;

public class ProfileDbContext : DbContext
{
    public ProfileDbContext(DbContextOptions<ProfileDbContext> options) : base(options)
    {
    }

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<UserPreference> UserPreferences => Set<UserPreference>();
    public DbSet<MutedTag> MutedTags => Set<MutedTag>();
    public DbSet<UserBlock> UserBlocks => Set<UserBlock>();
    public DbSet<MentorshipRequest> MentorshipRequests => Set<MentorshipRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("profile_service");

        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.ToTable("UserProfiles", "profile_service");
            entity.HasKey(e => e.UserProfileId);
            entity.HasIndex(e => e.UserId).IsUnique();
            entity.HasIndex(e => e.StudentCode).IsUnique();
            entity.Property(e => e.DisplayName).HasMaxLength(255).IsRequired();
            entity.Property(e => e.AvatarUrl).HasMaxLength(500);
            entity.Property(e => e.Bio).HasMaxLength(1000);
            entity.Property(e => e.StudentCode).HasMaxLength(50);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");
        });

        modelBuilder.Entity<UserPreference>(entity =>
        {
            entity.ToTable("UserPreferences", "profile_service");
            entity.HasKey(e => e.UserPreferenceId);
            entity.HasIndex(e => e.UserProfileId).IsUnique();
            entity.Property(e => e.Language).HasMaxLength(20).HasDefaultValue("vi");
            entity.Property(e => e.Theme).HasMaxLength(20).HasDefaultValue("System");
            entity.Property(e => e.ProfileVisibility).HasMaxLength(30).HasDefaultValue("Public");
            entity.Property(e => e.ShowAcademicInformation).HasDefaultValue(true);
            entity.Property(e => e.AllowMentorshipRequests).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("NOW()");

            entity.HasOne(e => e.UserProfile)
                  .WithOne(p => p.Preference)
                  .HasForeignKey<UserPreference>(e => e.UserProfileId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MutedTag>(entity =>
        {
            entity.ToTable("MutedTags", "profile_service");
            entity.HasKey(e => e.MutedTagId);
            entity.HasIndex(e => new { e.UserProfileId, e.TagId }).IsUnique();
            entity.Property(e => e.MutedAt).HasDefaultValueSql("NOW()");

            entity.HasOne(e => e.UserProfile)
                  .WithMany()
                  .HasForeignKey(e => e.UserProfileId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserBlock>(entity =>
        {
            entity.ToTable("UserBlocks", "profile_service");
            entity.HasKey(e => e.UserBlockId);
            entity.HasIndex(e => new { e.UserProfileId, e.BlockedUserId }).IsUnique();
            entity.Property(e => e.BlockedAt).HasDefaultValueSql("NOW()");

            entity.HasOne(e => e.UserProfile)
                  .WithMany()
                  .HasForeignKey(e => e.UserProfileId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MentorshipRequest>(entity =>
        {
            entity.ToTable("MentorshipRequests", "profile_service");
            entity.HasKey(e => e.MentorshipRequestId);
            entity.Property(e => e.Message).HasMaxLength(1000);
            entity.Property(e => e.Status).HasMaxLength(30).HasDefaultValue("Pending");
            entity.Property(e => e.RequestedAt).HasDefaultValueSql("NOW()");

            entity.HasOne(e => e.SenderProfile)
                  .WithMany()
                  .HasForeignKey(e => e.SenderProfileId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ReceiverProfile)
                  .WithMany()
                  .HasForeignKey(e => e.ReceiverProfileId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
