using Microsoft.EntityFrameworkCore;
using Profile.Domain.Entities;

namespace Profile.Infrastructure.Persistence.Context;

// DbContext của Profile Service (kế thừa IntegrationDbContext để hỗ trợ outbox/messaging trong schema Profile)
public class ProfileDbContext : FHub.Messaging.IntegrationDbContext
{
    public ProfileDbContext(DbContextOptions<ProfileDbContext> options) : base(options, "Profile")
    {
    }

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<MutedTag> MutedTags => Set<MutedTag>();
    public DbSet<ProfileLink> ProfileLinks => Set<ProfileLink>();
    public DbSet<DataExportRequest> DataExportRequests => Set<DataExportRequest>();

    // Cấu hình schema "Profile", ánh xạ bảng, khóa chính, ràng buộc duy nhất và quan hệ giữa các entity
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("Profile");

        // Cấu hình bảng UserProfiles với chỉ mục duy nhất trên UserId
        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.ToTable("UserProfiles");
            entity.HasKey(e => e.ProfileId);
            entity.Property(e => e.ProfileId).ValueGeneratedOnAdd();

            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.FullName).HasMaxLength(150).IsRequired();
            entity.Property(e => e.DisplayName).HasMaxLength(100);
            entity.Property(e => e.Bio).HasMaxLength(1000);
            entity.Property(e => e.AvatarUrl).HasMaxLength(1000);
            entity.Property(e => e.CampusId);
            entity.Property(e => e.MajorId);
            entity.Property(e => e.SpecializationId);
            entity.Property(e => e.CurrentSemester);
            entity.Property(e => e.GraduationYear);
            entity.Property(e => e.ProfileVisibility).HasMaxLength(30).IsRequired().HasDefaultValue("PUBLIC");
            entity.Property(e => e.ShowVoteHistory).IsRequired().HasDefaultValue(true);
            entity.Property(e => e.ShowContributionHistory).IsRequired().HasDefaultValue(true);
            entity.Property(e => e.AllowSearchEngineIndexing).IsRequired().HasDefaultValue(false);
            entity.Property(e => e.FeedPreferenceJson).HasColumnType("text");
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.DeletedAt).HasColumnType("timestamp without time zone");

            entity.HasIndex(e => e.UserId)
                  .IsUnique()
                  .HasDatabaseName("uq_userprofiles_userid");
        });

        // Cấu hình bảng MutedTags với chỉ mục duy nhất (ProfileId, SemanticTagId)
        modelBuilder.Entity<MutedTag>(entity =>
        {
            entity.ToTable("MutedTags");
            entity.HasKey(e => e.MutedTagId);
            entity.Property(e => e.MutedTagId).ValueGeneratedOnAdd();

            entity.Property(e => e.ProfileId).IsRequired();
            entity.Property(e => e.SemanticTagId).IsRequired();
            entity.Property(e => e.MutedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(e => new { e.ProfileId, e.SemanticTagId })
                  .IsUnique()
                  .HasDatabaseName("uq_mutedtags_profileid_semantictagid");

            entity.HasOne(e => e.Profile)
                  .WithMany(p => p.MutedTags)
                  .HasForeignKey(e => e.ProfileId)
                  .HasConstraintName("fk_mutedtags_profiles");
        });

        // Cấu hình bảng ProfileLinks với chỉ mục duy nhất (ProfileId, PlatformName)
        modelBuilder.Entity<ProfileLink>(entity =>
        {
            entity.ToTable("ProfileLinks");
            entity.HasKey(e => e.ProfileLinkId);
            entity.Property(e => e.ProfileLinkId).ValueGeneratedOnAdd();

            entity.Property(e => e.ProfileId).IsRequired();
            entity.Property(e => e.PlatformName).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Url).HasMaxLength(1000).IsRequired();
            entity.Property(e => e.DisplayOrder).IsRequired().HasDefaultValue(0);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(e => new { e.ProfileId, e.PlatformName })
                  .IsUnique()
                  .HasDatabaseName("uq_profilelinks_profileid_platformname");

            entity.HasOne(e => e.Profile)
                  .WithMany(p => p.ProfileLinks)
                  .HasForeignKey(e => e.ProfileId)
                  .HasConstraintName("fk_profilelinks_profiles");
        });

        // Cấu hình bảng DataExportRequests liên kết N-1 với UserProfiles
        modelBuilder.Entity<DataExportRequest>(entity =>
        {
            entity.ToTable("DataExportRequests");
            entity.HasKey(e => e.DataExportRequestId);
            entity.Property(e => e.DataExportRequestId).ValueGeneratedOnAdd();

            entity.Property(e => e.ProfileId).IsRequired();
            entity.Property(e => e.ExportFormat).HasMaxLength(20).IsRequired().HasDefaultValue("JSON");
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired().HasDefaultValue("PENDING");
            entity.Property(e => e.ExportFileUrl).HasMaxLength(1000);
            entity.Property(e => e.FailureReason).HasMaxLength(500);
            entity.Property(e => e.RequestedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.CompletedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.ExpiresAt).HasColumnType("timestamp without time zone");

            entity.HasOne(e => e.Profile)
                  .WithMany(p => p.DataExportRequests)
                  .HasForeignKey(e => e.ProfileId)
                  .HasConstraintName("fk_dataexportrequests_profiles");
        });
    }
}
