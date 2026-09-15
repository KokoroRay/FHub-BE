using System;
using Microsoft.EntityFrameworkCore;
using Governance.Infrastructure.Persistence.Context;

namespace Governance.UnitTests.Helpers;

public static class TestDbContextFactory
{
    public static GovernanceDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<GovernanceDbContext>()
            .UseInMemoryDatabase(databaseName: $"GovernanceTestDb_{Guid.NewGuid()}")
            .Options;

        var context = new GovernanceDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}
