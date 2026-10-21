using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Taxonomy.Domain.Entities;
using Taxonomy.Infrastructure.Persistence.Context;
using Taxonomy.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Taxonomy.UnitTests.Repositories;

public class SemanticTagRepositoryTests : IDisposable
{
    private readonly TaxonomyDbContext _context;
    private readonly SemanticTagRepository _repository;

    public SemanticTagRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<TaxonomyDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new TaxonomyDbContext(options);
        var loggerMock = new Mock<ILogger<SemanticTagRepository>>();
        _repository = new SemanticTagRepository(_context, loggerMock.Object);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    [Fact]
    public async Task AddAsync_And_GetByIdAsync_ShouldWork()
    {
        var tag = new SemanticTag
        {
            SemanticTagId = 1,
            TagName = "csharp",
            NormalizedName = "csharp",
            Status = "ACTIVE",
            IsAiGenerated = false
        };

        await _repository.AddAsync(tag);
        await _repository.SaveChangesAsync();

        var found = await _repository.GetByIdAsync(1);
        found.Should().NotBeNull();
        found!.TagName.Should().Be("csharp");
    }

    [Fact]
    public async Task GetByNormalizedNameAsync_ShouldFindTag()
    {
        var tag = new SemanticTag
        {
            SemanticTagId = 2,
            TagName = "ASP.NET Core",
            NormalizedName = "aspnet-core",
            Status = "ACTIVE"
        };
        _context.SemanticTags.Add(tag);
        await _context.SaveChangesAsync();

        var found = await _repository.GetByNormalizedNameAsync("aspnet-core");
        found.Should().NotBeNull();
        found!.SemanticTagId.Should().Be(2);

        var notFound = await _repository.GetByNormalizedNameAsync("missing");
        notFound.Should().BeNull();
    }

    [Fact]
    public async Task ExistsNormalizedNameAsync_ShouldVerifyUniqueness()
    {
        var tag = new SemanticTag
        {
            SemanticTagId = 3,
            TagName = "Python",
            NormalizedName = "python",
            Status = "ACTIVE"
        };
        _context.SemanticTags.Add(tag);
        await _context.SaveChangesAsync();

        var exists = await _repository.ExistsNormalizedNameAsync("python");
        exists.Should().BeTrue();

        var existsExcludingSelf = await _repository.ExistsNormalizedNameAsync("python", excludeTagId: 3);
        existsExcludingSelf.Should().BeFalse();

        var notExists = await _repository.ExistsNormalizedNameAsync("golang");
        notExists.Should().BeFalse();
    }

    [Fact]
    public async Task GetPagedAsync_FilteringAndSorting_ShouldWork()
    {
        var t1 = new SemanticTag { SemanticTagId = 10, TagName = "A_Tag", NormalizedName = "a_tag", Status = "ACTIVE", IsAiGenerated = false, CreatedAt = DateTime.UtcNow.AddMinutes(-10) };
        var t2 = new SemanticTag { SemanticTagId = 11, TagName = "B_Tag", NormalizedName = "b_tag", Status = "PENDING", IsAiGenerated = true, CreatedAt = DateTime.UtcNow.AddMinutes(-5) };
        var t3 = new SemanticTag { SemanticTagId = 12, TagName = "C_Tag", NormalizedName = "c_tag", Status = "ACTIVE", IsAiGenerated = true, CreatedAt = DateTime.UtcNow };

        _context.SemanticTags.AddRange(t1, t2, t3);
        await _context.SaveChangesAsync();

        // Filter status = ACTIVE, isAiGenerated = true
        var (items, count, _) = await _repository.GetPagedAsync(
            searchTerm: null,
            status: "ACTIVE",
            isAiGenerated: true,
            sortBy: "name",
            sortDir: "asc",
            pageNumber: 1,
            pageSize: 10
        );

        count.Should().Be(1);
        items.First().SemanticTagId.Should().Be(12);
    }
}
