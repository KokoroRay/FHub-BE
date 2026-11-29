using Microsoft.EntityFrameworkCore;
using Identity.Domain.Entities;

namespace Identity.Infrastructure.Persistence.Context;

// DbContext chính của Identity Service, kế thừa IntegrationDbContext để hỗ trợ Outbox/Inbox messaging trong schema Identity
public class IdentityDbContext : FHub.Messaging.IntegrationDbContext
{
    public IdentityDbContext(DbContextOptions<IdentityDbContext> options) : base(options, "Identity")
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<ExternalLogin> ExternalLogins => Set<ExternalLogin>();
    public DbSet<AccountDevice> AccountDevices => Set<AccountDevice>();
    public DbSet<AccountSession> AccountSessions => Set<AccountSession>();
    public DbSet<AuthToken> AuthTokens => Set<AuthToken>();
    public DbSet<LoginAttempt> LoginAttempts => Set<LoginAttempt>();
    public DbSet<AccountStatusHistory> AccountStatusHistory => Set<AccountStatusHistory>();

    // Alias giữ tương thích ngược với các repository cũ
    public DbSet<AccountDevice> UserDevices => AccountDevices;
    public DbSet<AccountSession> UserSessions => AccountSessions;

    // Cấu hình schema, bảng, khóa chính, chỉ mục duy nhất và quan hệ khóa ngoại cho toàn bộ entity
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("Identity");

        // Bỏ qua entity UserRole cũ không còn dùng trong mô hình bảng hiện tại
        modelBuilder.Ignore<UserRole>();

        // Cấu hình bảng Users (tài khoản người dùng/sinh viên)
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(e => e.UserId);
            entity.Property(e => e.UserId).ValueGeneratedOnAdd();

            entity.Property(e => e.Email).HasMaxLength(255).IsRequired();
            entity.Property(e => e.NormalizedEmail).HasMaxLength(320).IsRequired();
            entity.Property(e => e.PasswordHash).HasMaxLength(500);
            entity.Property(e => e.StudentCode).HasMaxLength(20);
            entity.Property(e => e.EmailVerifiedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.AcademicStatus).HasMaxLength(30).IsRequired().HasDefaultValue("STUDYING");
            entity.Property(e => e.VerificationStatus).HasMaxLength(30).IsRequired().HasDefaultValue("UNVERIFIED");
            entity.Property(e => e.VerificationMethod).HasMaxLength(30);
            entity.Property(e => e.VerifiedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.TwoFactorEnabled).IsRequired().HasDefaultValue(false);
            entity.Property(e => e.TwoFactorMethod).HasMaxLength(30);
            entity.Property(e => e.TwoFactorSecretEncrypted).HasMaxLength(500);
            entity.Property(e => e.FailedLoginCount).IsRequired().HasDefaultValue(0);
            entity.Property(e => e.LockedUntil).HasColumnType("timestamp without time zone");
            entity.Property(e => e.AccountStatus).HasMaxLength(30).IsRequired().HasDefaultValue("PENDING");
            entity.Property(e => e.TokenVersion).IsRequired().HasDefaultValue(0);
            entity.Property(e => e.PasswordChangedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.LastLoginAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.DeletedAt).HasColumnType("timestamp without time zone");

            entity.HasIndex(e => e.NormalizedEmail)
                  .IsUnique()
                  .HasDatabaseName("uq_users_normalizedemail");

            // Bỏ qua các thuộc tính suy luận runtime và alias tương thích ngược
            entity.Ignore(e => e.UserType);
            entity.Ignore(e => e.UserDevices);
            entity.Ignore(e => e.UserSessions);
        });

        // Cấu hình bảng Roles (danh mục vai trò phân quyền)
        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");
            entity.HasKey(e => e.RoleId);
            entity.Property(e => e.RoleId).ValueGeneratedOnAdd();

            entity.Property(e => e.RoleCode).HasMaxLength(50).IsRequired();
            entity.Property(e => e.RoleName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsSystemRole).IsRequired().HasDefaultValue(true);
            entity.Property(e => e.IsActive).IsRequired().HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(e => e.RoleCode)
                  .IsUnique()
                  .HasDatabaseName("uq_roles_rolecode");
        });

        // Cấu hình bảng Staff (tài khoản nhân sự vận hành liên kết 1-nhiều với Roles)
        modelBuilder.Entity<Staff>(entity =>
        {
            entity.ToTable("Staff");
            entity.HasKey(e => e.StaffId);
            entity.Property(e => e.StaffId).ValueGeneratedOnAdd();

            entity.Property(e => e.RoleId).IsRequired();
            entity.Property(e => e.Email).HasMaxLength(255).IsRequired();
            entity.Property(e => e.NormalizedEmail).HasMaxLength(320).IsRequired();
            entity.Property(e => e.PasswordHash).HasMaxLength(500);
            entity.Property(e => e.StaffCode).HasMaxLength(30);
            entity.Property(e => e.EmailVerifiedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.VerificationStatus).HasMaxLength(30).IsRequired().HasDefaultValue("UNVERIFIED");
            entity.Property(e => e.VerificationMethod).HasMaxLength(30);
            entity.Property(e => e.VerifiedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.TwoFactorEnabled).IsRequired().HasDefaultValue(false);
            entity.Property(e => e.TwoFactorMethod).HasMaxLength(30);
            entity.Property(e => e.TwoFactorSecretEncrypted).HasMaxLength(500);
            entity.Property(e => e.FailedLoginCount).IsRequired().HasDefaultValue(0);
            entity.Property(e => e.LockedUntil).HasColumnType("timestamp without time zone");
            entity.Property(e => e.AccountStatus).HasMaxLength(30).IsRequired().HasDefaultValue("ACTIVE");
            entity.Property(e => e.TokenVersion).IsRequired().HasDefaultValue(0);
            entity.Property(e => e.PasswordChangedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.LastLoginAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.DeletedAt).HasColumnType("timestamp without time zone");

            entity.HasIndex(e => e.NormalizedEmail)
                  .IsUnique()
                  .HasDatabaseName("uq_staff_normalizedemail");

            entity.HasOne(e => e.Role)
                  .WithMany(r => r.StaffMembers)
                  .HasForeignKey(e => e.RoleId)
                  .HasConstraintName("fk_staff_roles");
        });

        // Cấu hình bảng ExternalLogins (liên kết tài khoản SSO như Google)
        modelBuilder.Entity<ExternalLogin>(entity =>
        {
            entity.ToTable("ExternalLogins");
            entity.HasKey(e => e.ExternalLoginId);
            entity.Property(e => e.ExternalLoginId).ValueGeneratedOnAdd();

            entity.Property(e => e.UserId);
            entity.Property(e => e.StaffId);
            entity.Property(e => e.Provider).HasMaxLength(50).IsRequired();
            entity.Property(e => e.ProviderUserId).HasMaxLength(255).IsRequired();
            entity.Property(e => e.ProviderEmail).HasMaxLength(255);
            entity.Property(e => e.LinkedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.LastLoginAt).HasColumnType("timestamp without time zone");

            entity.HasIndex(e => new { e.Provider, e.ProviderUserId })
                  .IsUnique()
                  .HasDatabaseName("uq_extlogins_provider_userid");

            entity.HasIndex(e => new { e.UserId, e.Provider })
                  .IsUnique()
                  .HasDatabaseName("uq_extlogins_userid_provider");

            entity.HasIndex(e => new { e.StaffId, e.Provider })
                  .IsUnique()
                  .HasDatabaseName("uq_extlogins_staffid_provider");

            entity.HasOne(e => e.User)
                  .WithMany(u => u.ExternalLogins)
                  .HasForeignKey(e => e.UserId)
                  .HasConstraintName("fk_extlogins_users");

            entity.HasOne(e => e.Staff)
                  .WithMany(s => s.ExternalLogins)
                  .HasForeignKey(e => e.StaffId)
                  .HasConstraintName("fk_extlogins_staff");
        });

        // Cấu hình bảng AccountDevices (thiết bị đăng nhập và trạng thái tin cậy)
        modelBuilder.Entity<AccountDevice>(entity =>
        {
            entity.ToTable("AccountDevices");
            entity.HasKey(e => e.DeviceId);
            entity.Property(e => e.DeviceId).ValueGeneratedOnAdd();

            entity.Property(e => e.UserId);
            entity.Property(e => e.StaffId);
            entity.Property(e => e.DeviceFingerprint).HasMaxLength(255).IsRequired();
            entity.Property(e => e.DeviceName).HasMaxLength(150);
            entity.Property(e => e.DeviceType).HasMaxLength(50);
            entity.Property(e => e.OperatingSystem).HasMaxLength(100);
            entity.Property(e => e.Browser).HasMaxLength(100);
            entity.Property(e => e.IsTrusted).IsRequired().HasDefaultValue(false);
            entity.Property(e => e.FirstSeenAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.LastSeenAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.RevokedAt).HasColumnType("timestamp without time zone");

            entity.HasIndex(e => new { e.UserId, e.DeviceFingerprint })
                  .IsUnique()
                  .HasDatabaseName("uq_accountdevices_userid_fingerprint");

            entity.HasOne(e => e.User)
                  .WithMany(u => u.AccountDevices)
                  .HasForeignKey(e => e.UserId)
                  .HasConstraintName("fk_accountdevices_users");

            entity.HasOne(e => e.Staff)
                  .WithMany(s => s.AccountDevices)
                  .HasForeignKey(e => e.StaffId)
                  .HasConstraintName("fk_accountdevices_staff");
        });

        // Cấu hình bảng AccountSessions (phiên đăng nhập và refresh token đã băm)
        modelBuilder.Entity<AccountSession>(entity =>
        {
            entity.ToTable("AccountSessions");
            entity.HasKey(e => e.SessionId);
            entity.Property(e => e.SessionId).ValueGeneratedOnAdd();

            entity.Property(e => e.UserId);
            entity.Property(e => e.StaffId);
            entity.Property(e => e.DeviceId);
            entity.Property(e => e.RefreshTokenHash).HasMaxLength(512).IsRequired();
            entity.Property(e => e.RefreshTokenExpiresAt).HasColumnType("timestamp without time zone").IsRequired();
            entity.Property(e => e.IpAddress).HasMaxLength(45);
            entity.Property(e => e.UserAgent).HasMaxLength(1000);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.LastActiveAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.RevokedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.RevokeReason).HasMaxLength(255);

            entity.HasIndex(e => e.RefreshTokenHash)
                  .IsUnique()
                  .HasDatabaseName("uq_accountsessions_refreshtokenhash");

            entity.HasOne(e => e.User)
                  .WithMany(u => u.AccountSessions)
                  .HasForeignKey(e => e.UserId)
                  .HasConstraintName("fk_accountsessions_users");

            entity.HasOne(e => e.Staff)
                  .WithMany(s => s.AccountSessions)
                  .HasForeignKey(e => e.StaffId)
                  .HasConstraintName("fk_accountsessions_staff");

            entity.HasOne(e => e.Device)
                  .WithMany(d => d.AccountSessions)
                  .HasForeignKey(e => e.DeviceId)
                  .HasConstraintName("fk_accountsessions_devices");
        });

        // Cấu hình bảng AuthTokens (token dùng một lần cho 2FA và đặt lại mật khẩu)
        modelBuilder.Entity<AuthToken>(entity =>
        {
            entity.ToTable("AuthTokens");
            entity.HasKey(e => e.AuthTokenId);
            entity.Property(e => e.AuthTokenId).ValueGeneratedOnAdd();

            entity.Property(e => e.UserId);
            entity.Property(e => e.StaffId);
            entity.Property(e => e.TokenType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.TokenHash).HasMaxLength(512).IsRequired();
            entity.Property(e => e.ExpiresAt).HasColumnType("timestamp without time zone").IsRequired();
            entity.Property(e => e.UsedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.RevokedAt).HasColumnType("timestamp without time zone");
            entity.Property(e => e.AttemptCount).IsRequired().HasDefaultValue(0);
            entity.Property(e => e.RequestedIpAddress).HasMaxLength(45);
            entity.Property(e => e.CreatedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(e => e.TokenHash)
                  .IsUnique()
                  .HasDatabaseName("uq_authtokens_tokenhash");

            entity.HasOne(e => e.User)
                  .WithMany(u => u.AuthTokens)
                  .HasForeignKey(e => e.UserId)
                  .HasConstraintName("fk_authtokens_users");

            entity.HasOne(e => e.Staff)
                  .WithMany(s => s.AuthTokens)
                  .HasForeignKey(e => e.StaffId)
                  .HasConstraintName("fk_authtokens_staff");
        });

        // Cấu hình bảng LoginAttempts (nhật ký các lần thử đăng nhập)
        modelBuilder.Entity<LoginAttempt>(entity =>
        {
            entity.ToTable("LoginAttempts");
            entity.HasKey(e => e.LoginAttemptId);
            entity.Property(e => e.LoginAttemptId).ValueGeneratedOnAdd();

            entity.Property(e => e.UserId);
            entity.Property(e => e.StaffId);
            entity.Property(e => e.AttemptedIdentifier).HasMaxLength(255).IsRequired();
            entity.Property(e => e.LoginMethod).HasMaxLength(50).IsRequired();
            entity.Property(e => e.IpAddress).HasMaxLength(45);
            entity.Property(e => e.UserAgent).HasMaxLength(1000);
            entity.Property(e => e.DeviceFingerprint).HasMaxLength(255);
            entity.Property(e => e.IsSuccessful).IsRequired();
            entity.Property(e => e.FailureReason).HasMaxLength(255);
            entity.Property(e => e.AttemptedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.User)
                  .WithMany(u => u.LoginAttempts)
                  .HasForeignKey(e => e.UserId)
                  .HasConstraintName("fk_loginattempts_users");

            entity.HasOne(e => e.Staff)
                  .WithMany(s => s.LoginAttempts)
                  .HasForeignKey(e => e.StaffId)
                  .HasConstraintName("fk_loginattempts_staff");
        });

        // Cấu hình bảng AccountStatusHistory (lịch sử thay đổi trạng thái tài khoản)
        modelBuilder.Entity<AccountStatusHistory>(entity =>
        {
            entity.ToTable("AccountStatusHistory");
            entity.HasKey(e => e.StatusHistoryId);
            entity.Property(e => e.StatusHistoryId).ValueGeneratedOnAdd();

            entity.Property(e => e.UserId);
            entity.Property(e => e.StaffId);
            entity.Property(e => e.OldStatus).HasMaxLength(30);
            entity.Property(e => e.NewStatus).HasMaxLength(30).IsRequired();
            entity.Property(e => e.Reason).HasMaxLength(500);
            entity.Property(e => e.ChangeSource).HasMaxLength(30).IsRequired();
            entity.Property(e => e.SourceActorId);
            entity.Property(e => e.SourceActorType).HasMaxLength(20);
            entity.Property(e => e.ChangedAt).HasColumnType("timestamp without time zone").IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Ignore(e => e.SourceActionId);

            entity.HasOne(e => e.User)
                  .WithMany(u => u.AccountStatusHistories)
                  .HasForeignKey(e => e.UserId)
                  .HasConstraintName("fk_accstatushistory_users");

            entity.HasOne(e => e.Staff)
                  .WithMany(s => s.AccountStatusHistories)
                  .HasForeignKey(e => e.StaffId)
                  .HasConstraintName("fk_accstatushistory_staff");
        });
    }
}
