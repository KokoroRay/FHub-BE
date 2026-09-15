using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;
using Identity.Domain.Entities;
using Identity.Infrastructure.Persistence.Repositories;
using Identity.UnitTests.Helpers;

namespace Identity.UnitTests.Persistence;

public class UserRepositoryTests
{
    [Fact]
    public async Task UserRepository_AddAndGetByIdAsync_ShouldReturnUserWithRole()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var repo = new UserRepository(context);
        var role = new Role { RoleName = "Staff" };
        await context.Roles.AddAsync(role);
        await context.SaveChangesAsync();

        var user = new User
        {
            Email = "repo.user@fpt.edu.vn",
            FullName = "Repo User",
            RoleId = role.RoleId
        };

        // Act
        await repo.AddAsync(user);
        var fetched = await repo.GetByIdAsync(user.UserId);

        // Assert
        fetched.Should().NotBeNull();
        fetched!.Email.Should().Be("repo.user@fpt.edu.vn");
        fetched.Role.Should().NotBeNull();
        fetched.Role!.RoleName.Should().Be("Staff");
    }

    [Fact]
    public async Task UserRepository_GetByEmailAsync_ShouldReturnCorrectUser()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var repo = new UserRepository(context);
        var role = new Role { RoleName = "Student" };
        await context.Roles.AddAsync(role);
        await context.SaveChangesAsync();

        var user = new User
        {
            Email = "target@fpt.edu.vn",
            FullName = "Target User",
            RoleId = role.RoleId
        };
        await repo.AddAsync(user);

        // Act
        var result = await repo.GetByEmailAsync("target@fpt.edu.vn");
        var notFound = await repo.GetByEmailAsync("nonexistent@fpt.edu.vn");

        // Assert
        result.Should().NotBeNull();
        result!.FullName.Should().Be("Target User");
        notFound.Should().BeNull();
    }

    [Fact]
    public async Task UserRepository_GetAllAsync_ShouldReturnAllUsers()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var repo = new UserRepository(context);
        var role = new Role { RoleName = "Student" };
        await context.Roles.AddAsync(role);
        await context.SaveChangesAsync();

        var u1 = new User { Email = "u1@fpt.edu.vn", FullName = "User 1", RoleId = role.RoleId };
        var u2 = new User { Email = "u2@fpt.edu.vn", FullName = "User 2", RoleId = role.RoleId };
        await repo.AddAsync(u1);
        await repo.AddAsync(u2);

        // Act
        var all = (await repo.GetAllAsync()).ToList();

        // Assert
        all.Should().HaveCount(2);
        all.Select(u => u.Email).Should().Contain(new[] { "u1@fpt.edu.vn", "u2@fpt.edu.vn" });
    }
}
