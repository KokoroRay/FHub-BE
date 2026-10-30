using Identity.Application.Interfaces;
using Identity.Infrastructure.Persistence;
using Identity.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Identity.Tests.Repositories;

public sealed class IdentityDataSeederTests
{
    [Fact]
    public async Task Seeding_is_idempotent_and_preserves_existing_security_state()
    {
        await using var db = new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(x => x.HashPassword(It.IsAny<string>())).Returns("test-hash");
        var seeder = new IdentityDataSeeder(db, hasher.Object, NullLogger<IdentityDataSeeder>.Instance);
        await seeder.SeedAsync();
        Assert.Equal(7, await db.Roles.CountAsync());
        Assert.Equal(6, await db.Users.CountAsync());
        Assert.Equal(4, await db.Staff.CountAsync());
        var user = await db.Users.SingleAsync(x => x.Email == "student@fhub.com.vn");
        user.AccountStatus = "SUSPENDED"; user.FailedLoginCount = 5; user.LockedUntil = DateTime.UtcNow.AddHours(1);
        var employee = await db.Staff.SingleAsync(x => x.Email == "admin@fhub.com.vn");
        employee.AccountStatus = "DELETED"; employee.DeletedAt = DateTime.UtcNow;
        employee.FailedLoginCount = 5; employee.LockedUntil = DateTime.UtcNow.AddHours(1);
        await db.SaveChangesAsync();
        await seeder.SeedAsync();
        Assert.Equal(7, await db.Roles.CountAsync()); Assert.Equal(6, await db.Users.CountAsync()); Assert.Equal(4, await db.Staff.CountAsync());
        Assert.Equal("SUSPENDED", user.AccountStatus); Assert.Equal(5, user.FailedLoginCount); Assert.NotNull(user.LockedUntil);
        Assert.Equal("DELETED", employee.AccountStatus); Assert.Equal(5, employee.FailedLoginCount); Assert.NotNull(employee.LockedUntil); Assert.NotNull(employee.DeletedAt);
        var twoFactor = await db.Staff.SingleAsync(x => x.Email == "admin2fa@fhub.com.vn");
        Assert.True(twoFactor.TwoFactorEnabled); Assert.NotNull(twoFactor.TwoFactorSecretEncrypted);
    }
}
