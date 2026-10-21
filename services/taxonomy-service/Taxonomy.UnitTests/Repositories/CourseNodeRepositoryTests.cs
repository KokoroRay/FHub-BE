using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Taxonomy.Domain.Entities;
using Taxonomy.Infrastructure.Persistence.Context;
using Taxonomy.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Taxonomy.UnitTests.Repositories;

public class CourseNodeRepositoryTests : IDisposable
{
    private readonly TaxonomyDbContext _context;
    private readonly CourseNodeRepository _repository;

    public CourseNodeRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<TaxonomyDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new TaxonomyDbContext(options);
        var loggerMock = new Mock<ILogger<CourseNodeRepository>>();
        _repository = new CourseNodeRepository(_context, loggerMock.Object);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    [Fact]
    public async Task AddAsync_And_GetByIdAsync_ShouldWork()
    {
        var course = new Course
        {
            CourseId = 1,
            CourseCode = "PRN211",
            CourseName = "Basic .NET",
            CreditCount = 3,
            IsActive = true
        };

        await _repository.AddAsync(course);
        await _repository.SaveChangesAsync();

        var found = await _repository.GetByIdAsync(1);
        found.Should().NotBeNull();
        found!.CourseCode.Should().Be("PRN211");
    }

    [Fact]
    public async Task ExistsByCourseCodeAsync_ShouldWork()
    {
        var course = new Course
        {
            CourseId = 2,
            CourseCode = "SWP391",
            CourseName = "Software Project",
            IsActive = true
        };
        _context.Courses.Add(course);
        await _context.SaveChangesAsync();

        var exists = await _repository.ExistsByCourseCodeAsync("SWP391");
        exists.Should().BeTrue();

        var notExists = await _repository.ExistsByCourseCodeAsync("PRJ301");
        notExists.Should().BeFalse();
    }

    [Fact]
    public async Task GetPagedAsync_FilterByIsActive_ShouldWork()
    {
        var c1 = new Course { CourseId = 10, CourseCode = "C1", CourseName = "Course 1", IsActive = true, CreatedAt = DateTime.UtcNow };
        var c2 = new Course { CourseId = 11, CourseCode = "C2", CourseName = "Course 2", IsActive = false, CreatedAt = DateTime.UtcNow };

        _context.Courses.AddRange(c1, c2);
        await _context.SaveChangesAsync();

        var (items, count) = await _repository.GetPagedAsync(searchTerm: null, isActive: true, pageNumber: 1, pageSize: 10);
        count.Should().Be(1);
        items.First().CourseCode.Should().Be("C1");
    }

    [Fact]
    public async Task FollowerMethods_ShouldAddAndRetrieveFollowers()
    {
        var course = new Course
        {
            CourseId = 20,
            CourseCode = "EXE101",
            CourseName = "Experiential Entrepreneurship",
            IsActive = true
        };
        _context.Courses.Add(course);
        await _context.SaveChangesAsync();

        var follower = new CourseFollower
        {
            CourseId = 20,
            UserId = 100,
            FollowedAt = DateTime.UtcNow,
            UnfollowedAt = null
        };

        await _repository.AddFollowerAsync(follower);
        await _repository.SaveChangesAsync();

        var retrieved = await _repository.GetFollowerAsync(20, 100);
        retrieved.Should().NotBeNull();
        retrieved!.UserId.Should().Be(100);
        retrieved.UnfollowedAt.Should().BeNull();

        var count = await _repository.GetFollowersCountAsync(20);
        count.Should().Be(1);
    }
}
