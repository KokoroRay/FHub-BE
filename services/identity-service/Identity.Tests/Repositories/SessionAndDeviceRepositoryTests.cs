using Identity.Domain.Entities;
using Identity.Infrastructure.Persistence.Context;
using Identity.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Identity.Tests.Repositories;

public sealed class SessionAndDeviceRepositoryTests
{
    private static IdentityDbContext Open() => new(new DbContextOptionsBuilder<IdentityDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task Sessions_filter_owner_expiry_revocation_and_page_before_returning_results()
    {
        await using var db = Open();
        var repo = new UserSessionRepository(db);
        var now = DateTime.UtcNow;
        var active = new UserSession { UserId = 1, RefreshTokenHash = "active", RefreshTokenExpiresAt = now.AddHours(1), LastActiveAt = now };
        var revoked = new UserSession { UserId = 1, RefreshTokenHash = "revoked", RefreshTokenExpiresAt = now.AddHours(1), RevokedAt = now, LastActiveAt = now.AddMinutes(-1) };
        var expired = new UserSession { UserId = 1, RefreshTokenHash = "expired", RefreshTokenExpiresAt = now.AddHours(-1), LastActiveAt = now.AddMinutes(-2) };
        var employee = new UserSession { StaffId = 2, RefreshTokenHash = "staff", RefreshTokenExpiresAt = now.AddHours(1) };
        foreach (var s in new[] { active, revoked, expired, employee }) await repo.AddAsync(s);
        await repo.SaveChangesAsync();
        Assert.Equal(active.SessionId, (await repo.GetByIdAsync(active.SessionId))!.SessionId);
        Assert.Equal(active.SessionId, (await repo.GetByRefreshTokenHashAsync("active"))!.SessionId);
        Assert.Null(await repo.GetByIdAsync(long.MaxValue));
        Assert.Null(await repo.GetByRefreshTokenHashAsync("missing"));
        Assert.Equal(active.SessionId, Assert.Single(await repo.GetActiveSessionsByUserIdAsync(1)).SessionId);
        Assert.Equal(employee.SessionId, Assert.Single(await repo.GetActiveSessionsByStaffIdAsync(2)).SessionId);
        var all = await repo.GetSessionsPagedAsync(1, false, 2, 1);
        Assert.Equal(3, all.TotalCount); Assert.Equal(revoked.SessionId, Assert.Single(all.Items).SessionId);
        var onlyActive = await repo.GetSessionsPagedAsync(1, true, 1, 10);
        Assert.Equal(1, onlyActive.TotalCount);
        Assert.Empty((await repo.GetSessionsPagedAsync(99, false, 1, 10)).Items);
    }

    [Fact]
    public async Task Devices_are_scoped_by_owner_and_touch_preserves_unspecified_details()
    {
        await using var db = Open();
        var repo = new UserDeviceRepository(db);
        var device = new UserDevice { UserId = 1, DeviceFingerprint = "same", DeviceName = "old", DeviceType = "desktop", OperatingSystem = "Windows", Browser = "Chrome", LastSeenAt = DateTime.UtcNow.AddDays(-1) };
        var staffDevice = new UserDevice { StaffId = 2, DeviceFingerprint = "same" };
        await repo.AddAsync(device); await repo.AddAsync(staffDevice); await repo.SaveChangesAsync();
        Assert.Equal(device.DeviceId, (await repo.GetByUserAndFingerprintAsync(1, "same"))!.DeviceId);
        Assert.Equal(staffDevice.DeviceId, (await repo.GetByStaffAndFingerprintAsync(2, "same"))!.DeviceId);
        Assert.Equal(device.DeviceId, (await repo.GetByIdAsync(device.DeviceId))!.DeviceId);
        Assert.Null(await repo.GetByUserAndFingerprintAsync(99, "same"));
        Assert.Single(await repo.GetDevicesByUserIdAsync(1));
        var oldSeen = device.LastSeenAt;
        device.Touch(null, " ", "", null);
        Assert.True(device.LastSeenAt > oldSeen); Assert.Equal("old", device.DeviceName);
        Assert.Equal("desktop", device.DeviceType); Assert.Equal("Windows", device.OperatingSystem); Assert.Equal("Chrome", device.Browser);
        device.Touch("new", "mobile", "Android", "Firefox");
        Assert.Equal("new", device.DeviceName); Assert.Equal("mobile", device.DeviceType);
        Assert.Equal("Android", device.OperatingSystem); Assert.Equal("Firefox", device.Browser);
    }

    [Fact]
    public async Task Tokens_filter_staff_owner_type_and_validity_and_attempts_are_persisted()
    {
        await using var db = Open();
        var repo = new AuthTokenRepository(db);
        var now = DateTime.UtcNow;
        foreach (var token in new[] {
            new AuthToken { StaffId = 1, TokenType = "RESET", TokenHash = "valid", ExpiresAt = now.AddMinutes(10) },
            new AuthToken { StaffId = 1, TokenType = "RESET", TokenHash = "used", ExpiresAt = now.AddMinutes(10), UsedAt = now },
            new AuthToken { StaffId = 1, TokenType = "RESET", TokenHash = "revoked", ExpiresAt = now.AddMinutes(10), RevokedAt = now },
            new AuthToken { StaffId = 1, TokenType = "RESET", TokenHash = "expired", ExpiresAt = now.AddMinutes(-1) },
            new AuthToken { StaffId = 2, TokenType = "RESET", TokenHash = "other", ExpiresAt = now.AddMinutes(10) } }) await repo.AddAsync(token);
        await repo.SaveChangesAsync();
        Assert.Equal("valid", Assert.Single(await repo.GetActiveTokensByStaffIdAsync(1, "RESET")).TokenHash);
        Assert.Empty(await repo.GetActiveTokensByStaffIdAsync(1, "OTP"));
        var attempts = new LoginAttemptRepository(db);
        await attempts.AddAsync(new LoginAttempt { AttemptedIdentifier = "user@test.local", IsSuccessful = false });
        await attempts.SaveChangesAsync();
        Assert.Single(await db.LoginAttempts.ToListAsync());
    }
}

