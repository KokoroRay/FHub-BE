using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Domain.Entities;
using Identity.Infrastructure.Persistence.Context;

namespace Identity.Infrastructure.Persistence;

// Dịch vụ khởi tạo dữ liệu mặc định (vai trò hệ thống và tài khoản mẫu) cho cơ sở dữ liệu Identity
public sealed class IdentityDataSeeder
{
    private readonly IdentityDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<IdentityDataSeeder> _logger;

    public IdentityDataSeeder(
        IdentityDbContext context,
        IPasswordHasher passwordHasher,
        ILogger<IdentityDataSeeder> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    // Chạy quy trình nạp vai trò và tài khoản mặc định một cách an toàn (idempotent)
    public async Task SeedAsync()
    {
        try
        {
            await SeedRolesAsync();
            await SeedUsersAsync();
            await _context.SaveChangesAsync();
            _logger.LogInformation("Identity database seeding completed successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while seeding Identity database.");
        }
    }

    // Khởi tạo danh sách các vai trò hệ thống cốt lõi nếu chưa tồn tại trong bảng Roles
    private async Task SeedRolesAsync()
    {
        var roles = new[]
        {
            new Role { RoleCode = RoleConstants.Admin, RoleName = "Administrator", Description = "System Administrator with full access", IsSystemRole = true, IsActive = true },
            new Role { RoleCode = RoleConstants.Student, RoleName = "Student", Description = "FPT University Student (Base role)", IsSystemRole = true, IsActive = true },
            new Role { RoleCode = RoleConstants.Alumni, RoleName = "Alumni", Description = "FPT University Alumni (Inherits Student)", IsSystemRole = true, IsActive = true },
            new Role { RoleCode = RoleConstants.SchoolRepresentative, RoleName = "School Representative", Description = "FPT School Representative (Inherits Student)", IsSystemRole = true, IsActive = true },
            new Role { RoleCode = RoleConstants.CommunityModerator, RoleName = "Community Moderator", Description = "Community Content Moderator (Inherits Student)", IsSystemRole = true, IsActive = true },
            new Role { RoleCode = RoleConstants.Staff, RoleName = "Staff", Description = "University Staff Member", IsSystemRole = true, IsActive = true },
            new Role { RoleCode = RoleConstants.Guest, RoleName = "Guest", Description = "Unverified Guest User", IsSystemRole = true, IsActive = true }
        };

        foreach (var role in roles)
        {
            var exists = await _context.Roles.AnyAsync(r => r.RoleCode == role.RoleCode);
            if (!exists)
            {
                await _context.Roles.AddAsync(role);
            }
        }

        await _context.SaveChangesAsync();
    }

    // Model nội bộ mô tả thông tin tài khoản mẫu cần khởi tạo
    private sealed record SeedUserModel(
        string Email,
        string Password,
        string RoleCode,
        bool TwoFactorEnabled = false,
        string? TwoFactorMethod = null,
        string? TwoFactorSecret = null,
        string? StudentCode = null
    );

    // Khởi tạo các tài khoản mẫu (Admin, Admin 2FA, Student, Alumni, Moderator, SchoolRep) và bản ghi Staff tương ứng
    private async Task SeedUsersAsync()
    {
        var seedUsers = new[]
        {
            new SeedUserModel("admin@fhub.com.vn", "Admin@FHub2026!Secured", RoleConstants.Admin, StudentCode: "ADM001"),
            new SeedUserModel("admin2fa@fhub.com.vn", "Admin2FA@FHub2026!Key", RoleConstants.Admin, true, TwoFactorMethods.Totp, "N5XWY3DPO5XXE33O", StudentCode: "ADM002"),
            new SeedUserModel("student@fhub.com.vn", "Student@FHub2026!Learn", RoleConstants.Student, StudentCode: "HE163421"),
            new SeedUserModel("alumnihe140001@fpt.edu.vn", "Alumni@FHub2026!Network", RoleConstants.Alumni, StudentCode: "HE140001"),
            new SeedUserModel("moderator@fhub.com.vn", "Mod@FHub2026!Community", RoleConstants.CommunityModerator, StudentCode: "MOD001"),
            new SeedUserModel("schoolrep@fe.edu.vn", "SchoolRep@FHub2026!Campus", RoleConstants.SchoolRepresentative, StudentCode: "SCH001")
        };

        foreach (var item in seedUsers)
        {
            var normalized = item.Email.Trim().ToUpperInvariant();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalized);

            if (user == null)
            {
                user = new User
                {
                    Email = item.Email,
                    NormalizedEmail = normalized,
                    PasswordHash = _passwordHasher.HashPassword(item.Password),
                    StudentCode = item.StudentCode,
                    EmailVerifiedAt = DateTime.UtcNow,
                    VerificationStatus = "VERIFIED",
                    VerificationMethod = "SYSTEM_SEED",
                    VerifiedAt = DateTime.UtcNow,
                    TwoFactorEnabled = item.TwoFactorEnabled,
                    TwoFactorMethod = item.TwoFactorMethod,
                    TwoFactorSecretEncrypted = item.TwoFactorSecret,
                    AccountStatus = AccountStatusConstants.Active,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                user.DetermineAlumniStatus();

                await _context.Users.AddAsync(user);
                await _context.SaveChangesAsync();
            }
            // Không ghi đè thông tin đăng nhập, trạng thái, khóa hay 2FA của tài khoản đã tồn tại.

            var isStaffRole = item.RoleCode == RoleConstants.Admin ||
                              item.RoleCode == RoleConstants.CommunityModerator ||
                              item.RoleCode == RoleConstants.SchoolRepresentative ||
                              item.RoleCode == RoleConstants.Staff;

            // Nếu là vai trò nhân sự thì đồng thời tạo bản ghi tương ứng trong bảng Staff nếu chưa có
            if (isStaffRole)
            {
                var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleCode == item.RoleCode);
                if (role != null)
                {
                    var staff = await _context.Staff.FirstOrDefaultAsync(s => s.NormalizedEmail == normalized);
                    if (staff == null)
                    {
                        await _context.Staff.AddAsync(new Staff
                        {
                            RoleId = role.RoleId,
                            Email = item.Email,
                            NormalizedEmail = normalized,
                            PasswordHash = user.PasswordHash,
                            StaffCode = item.StudentCode ?? $"STF{user.UserId:D3}",
                            EmailVerifiedAt = DateTime.UtcNow,
                            VerificationStatus = "VERIFIED",
                            VerificationMethod = "SYSTEM_SEED",
                            VerifiedAt = DateTime.UtcNow,
                            TwoFactorEnabled = item.TwoFactorEnabled,
                            TwoFactorMethod = item.TwoFactorMethod,
                            TwoFactorSecretEncrypted = item.TwoFactorSecret,
                            AccountStatus = AccountStatusConstants.Active,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        });
                        await _context.SaveChangesAsync();
                    }
                    // Không bao giờ reset vai trò, trạng thái hay mật khẩu của Staff đã tồn tại khi triển khai lại.
                }
            }
        }

        await _context.SaveChangesAsync();
    }
}
