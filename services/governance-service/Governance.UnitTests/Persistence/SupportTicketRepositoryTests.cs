using System.Threading.Tasks;
using FluentAssertions;
using Xunit;
using Governance.Domain.Entities;
using Governance.Infrastructure.Persistence.Repositories;
using Governance.UnitTests.Helpers;

namespace Governance.UnitTests.Persistence;

public class SupportTicketRepositoryTests
{
    [Fact]
    public async Task SupportTicketRepository_CRUD_ShouldWorkProperly()
    {
        // Arrange
        using var context = TestDbContextFactory.CreateInMemoryDbContext();
        var repo = new SupportTicketRepository(context);

        var ticket = new SupportTicket
        {
            UserId = 1,
            Title = "Need Assistance",
            Description = "Details",
            Category = "Account",
            Priority = "High"
        };

        // Act
        await repo.AddAsync(ticket);
        var retrieved = await repo.GetByIdAsync(ticket.SupportTicketId);
        var all = await repo.GetAllAsync();

        // Assert
        retrieved.Should().NotBeNull();
        retrieved!.Title.Should().Be("Need Assistance");
        all.Should().HaveCount(1);
    }
}
