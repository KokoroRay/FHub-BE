using Identity.Domain.Entities;
using Identity.Infrastructure.Persistence;
using Identity.Infrastructure.Persistence.Context;
using Identity.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public sealed class SeederPreservationTests
{
    [Fact]
    public async Task DeploymentNeverResetsExistingCredentialsOrReactivatesSuspendedSeedAccounts()
    {
        using var context = new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        context.Roles.Add(new Role { RoleId = 1, RoleCode = "Admin", RoleName = "Administrator" });
        context.Users.Add(new User
        {
            UserId = 1, Email = "admin@fhub.com.vn", NormalizedEmail = "ADMIN@FHUB.COM.VN",
            PasswordHash = "existing-user-hash", AccountStatus = "SUSPENDED", FailedLoginCount = 9,
            TwoFactorEnabled = true, TwoFactorSecretEncrypted = "existing-user-mfa"
        });
        context.Staff.Add(new Staff
        {
            StaffId = 1, RoleId = 1, Email = "admin@fhub.com.vn", NormalizedEmail = "ADMIN@FHUB.COM.VN",
            PasswordHash = "existing-staff-hash", AccountStatus = "SUSPENDED", FailedLoginCount = 8,
            TwoFactorEnabled = true, TwoFactorSecretEncrypted = "existing-staff-mfa"
        });
        await context.SaveChangesAsync();
        await new IdentityDataSeeder(context, new Pbkdf2PasswordHasher(), NullLogger<IdentityDataSeeder>.Instance).SeedAsync();
        var user = await context.Users.SingleAsync(u => u.UserId == 1);
        var staff = await context.Staff.SingleAsync(s => s.StaffId == 1);
        Assert.Equal("existing-user-hash", user.PasswordHash);
        Assert.Equal("existing-staff-hash", staff.PasswordHash);
        Assert.Equal("SUSPENDED", user.AccountStatus);
        Assert.Equal("SUSPENDED", staff.AccountStatus);
        Assert.Equal(9, user.FailedLoginCount);
        Assert.Equal(8, staff.FailedLoginCount);
        Assert.Equal("existing-user-mfa", user.TwoFactorSecretEncrypted);
        Assert.Equal("existing-staff-mfa", staff.TwoFactorSecretEncrypted);
        Assert.True(await context.Users.AnyAsync(u => u.NormalizedEmail == "ADMIN2FA@FHUB.COM.VN"));
    }
}
