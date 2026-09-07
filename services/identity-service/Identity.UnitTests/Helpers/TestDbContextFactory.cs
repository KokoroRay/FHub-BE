using System;
using Microsoft.EntityFrameworkCore;
using Identity.Infrastructure.Persistence.Context;

namespace Identity.UnitTests.Helpers;

public static class TestDbContextFactory
{
    public static IdentityDbContext Create(string dbName = "")
    {
        var db = string.IsNullOrEmpty(dbName) ? Guid.NewGuid().ToString() : dbName;
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(databaseName: db)
            .Options;

        var context = new IdentityDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}
