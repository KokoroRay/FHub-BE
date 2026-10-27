using Microsoft.EntityFrameworkCore;
using Identity.Domain.Entities;
using Identity.Domain.Constants;
using Identity.Infrastructure.Persistence.Context;
using Identity.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Identity.Tests.Repositories;

public class RepositoriesTests
{
    private IdentityDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new IdentityDbContext(options);
    }

    [Fact]
    public async Task UserRepository_CRUD_And_Query_Works()
    {
        using var context = CreateDbContext();
        var repo = new UserRepository(context);

        var user = new User
        {
            UserId = 1,
            Email = "student@fpt.edu.vn",
            NormalizedEmail = "STUDENT@FPT.EDU.VN",
            StudentCode = "SE123456",
            AccountStatus = AccountStatusConstants.Active,
            AcademicStatus = "STUDYING",
            VerificationStatus = VerificationStatusConstants.Verified,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await repo.AddAsync(user);
        await context.SaveChangesAsync();

        var fetched = await repo.GetByIdAsync(1);
        Assert.NotNull(fetched);
        Assert.Equal("SE123456", fetched.StudentCode);

        var byEmail = await repo.GetByEmailAsync("student@fpt.edu.vn");
        Assert.NotNull(byEmail);

        var byNorm = await repo.GetByNormalizedEmailAsync("STUDENT@FPT.EDU.VN");
        Assert.NotNull(byNorm);

        // Roles check
        var roles = await repo.GetRolesByUserIdAsync(1);
        Assert.Contains(RoleConstants.Student, roles);

        // Update status
        await repo.UpdateAccountStatusAsync(1, AccountStatusConstants.Suspended, "Test reason", "Admin", 99);
        await context.SaveChangesAsync();
        Assert.Equal(AccountStatusConstants.Suspended, (await repo.GetByIdAsync(1))!.AccountStatus);

        // Detail
        var detail = await repo.GetUserDetailAsync(1);
        Assert.NotNull(detail);

        // Status history
        var history = await repo.GetStatusHistoryAsync(1);
        Assert.NotEmpty(history);

        // Paged
        var paged = await repo.GetUsersPagedAsync("Student", null, null, null, null, 1, 10);
        Assert.Single(paged.Items);
        Assert.Equal(1, paged.TotalCount);

        // Assign and revoke role
        var role = new Role { RoleId = 1, RoleCode = RoleConstants.Staff, RoleName = "Staff", IsActive = true };
        context.Roles.Add(role);
        await context.SaveChangesAsync();

        await repo.AssignRoleAsync(1, RoleConstants.Staff);
        await context.SaveChangesAsync();

        await repo.RevokeRoleAsync(1, RoleConstants.Staff);
        await context.SaveChangesAsync();

        var count = await repo.CountActiveAdminsAsync();
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task StaffRepository_CRUD_And_Query_Works()
    {
        using var context = CreateDbContext();
        var role = new Role { RoleId = 2, RoleCode = RoleConstants.Admin, RoleName = "Admin", IsActive = true };
        context.Roles.Add(role);
        await context.SaveChangesAsync();

        var repo = new StaffRepository(context);

        var staff = new Staff
        {
            StaffId = 10,
            Email = "admin@fpt.edu.vn",
            NormalizedEmail = "ADMIN@FPT.EDU.VN",
            StaffCode = "AD001",
            RoleId = 2,
            AccountStatus = AccountStatusConstants.Active,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await repo.AddAsync(staff);
        await context.SaveChangesAsync();

        var fetched = await repo.GetByIdAsync(10);
        Assert.NotNull(fetched);
        Assert.Equal("AD001", fetched.StaffCode);

        var byEmail = await repo.GetByEmailAsync("admin@fpt.edu.vn");
        Assert.NotNull(byEmail);

        var byStaffCode = await repo.GetByStaffCodeAsync("AD001");
        Assert.NotNull(byStaffCode);

        var byNorm = await repo.GetByNormalizedEmailAsync("ADMIN@FPT.EDU.VN");
        Assert.NotNull(byNorm);

        var roleCode = await repo.GetRoleCodeByStaffIdAsync(10);
        Assert.Equal(RoleConstants.Admin, roleCode);

        var fetchedRole = await repo.GetRoleByCodeAsync("ADMIN");
        Assert.NotNull(fetchedRole);

        var adminCount = await repo.CountActiveAdminsAsync();
        Assert.Equal(1, adminCount);

        var detail = await repo.GetStaffDetailAsync(10);
        Assert.NotNull(detail);

        var paged = await repo.GetStaffPagedAsync(null, null, null, null, null, 1, 10);
        Assert.Single(paged.Items);

        await repo.UpdateAccountStatusAsync(10, AccountStatusConstants.Suspended, "Rule violation", "Admin", 99);
        await context.SaveChangesAsync();
        Assert.Equal(AccountStatusConstants.Suspended, (await repo.GetByIdAsync(10))!.AccountStatus);
    }

    [Fact]
    public async Task UserSessionRepository_AuthTokenRepository_ExternalLoginRepository_Works()
    {
        using var context = CreateDbContext();
        var sessionRepo = new UserSessionRepository(context);
        var tokenRepo = new AuthTokenRepository(context);
        var loginRepo = new ExternalLoginRepository(context);

        var session = new AccountSession
        {
            SessionId = 100,
            UserId = 1,
            RefreshTokenHash = "refresh-123",
            UserAgent = "Chrome on Windows",
            IpAddress = "127.0.0.1",
            CreatedAt = DateTime.UtcNow,
            RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7)
        };

        context.AccountSessions.Add(session);
        await context.SaveChangesAsync();

        var byId = await sessionRepo.GetByIdAsync(100);
        Assert.NotNull(byId);

        var byRefresh = await sessionRepo.GetByRefreshTokenHashAsync("refresh-123");
        Assert.NotNull(byRefresh);

        var active = await sessionRepo.GetActiveSessionsByUserIdAsync(1);
        Assert.Single(active);

        var token = new AuthToken
        {
            AuthTokenId = 200,
            UserId = 1,
            TokenType = "REFRESH",
            TokenHash = "hash-123",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };

        await tokenRepo.AddAsync(token);
        await tokenRepo.SaveChangesAsync();

        var fetchedToken = await tokenRepo.GetByTokenHashAsync("hash-123", "REFRESH");
        Assert.NotNull(fetchedToken);

        var activeTokens = await tokenRepo.GetActiveTokensByUserIdAsync(1, "REFRESH");
        Assert.Single(activeTokens);

        var extLogin = new ExternalLogin
        {
            ExternalLoginId = 300,
            UserId = 1,
            Provider = "GOOGLE",
            ProviderUserId = "google-sub-123",
            LinkedAt = DateTime.UtcNow
        };

        await loginRepo.AddAsync(extLogin);
        await loginRepo.SaveChangesAsync();

        var fetchedExt = await loginRepo.GetByProviderAndProviderUserIdAsync("GOOGLE", "google-sub-123");
        Assert.NotNull(fetchedExt);

        var byUser = await loginRepo.GetByUserIdAndProviderAsync(1, "GOOGLE");
        Assert.NotNull(byUser);
    }
}
