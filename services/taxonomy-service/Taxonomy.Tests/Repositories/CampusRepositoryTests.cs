using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Taxonomy.Domain.Entities;
using Taxonomy.Infrastructure.Persistence.Context;
using Taxonomy.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Taxonomy.Tests.Repositories;

public class CampusRepositoryTests : IDisposable
{
    private readonly TaxonomyDbContext _context;
    private readonly CampusRepository _repository;

    public CampusRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<TaxonomyDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new TaxonomyDbContext(options);
        _repository = new CampusRepository(_context);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    [Fact]
    public async Task AddAsync_And_GetByIdAsync_ShouldWork()
    {
        var campus = new Campus
        {
            CampusId = 1,
            CampusCode = "HL",
            CampusName = "Hoa Lac",
            City = "Ha Noi",
            IsActive = true
        };

        await _repository.AddAsync(campus);
        await _repository.SaveChangesAsync();

        var found = await _repository.GetByIdAsync(1);
        found.Should().NotBeNull();
        found!.CampusCode.Should().Be("HL");
    }

    [Fact]
    public async Task GetByCodeAsync_ShouldWork()
    {
        var campus = new Campus { CampusId = 2, CampusCode = "HCM", CampusName = "Ho Chi Minh", City = "HCM", IsActive = true };
        _context.Campuses.Add(campus);
        await _context.SaveChangesAsync();

        var found = await _repository.GetByCodeAsync("hcm");
        found.Should().NotBeNull();
        found!.CampusId.Should().Be(2);
    }

    [Fact]
    public async Task GetPagedListAsync_ShouldFilterByIsActiveAndSearch()
    {
        var c1 = new Campus { CampusId = 10, CampusCode = "C1", CampusName = "Campus 1", City = "City A", IsActive = true, CreatedAt = DateTime.UtcNow };
        var c2 = new Campus { CampusId = 11, CampusCode = "C2", CampusName = "Campus 2", City = "City B", IsActive = false, CreatedAt = DateTime.UtcNow };

        _context.Campuses.AddRange(c1, c2);
        await _context.SaveChangesAsync();

        var (all, total) = await _repository.GetPagedListAsync(1, 10, null, null);
        total.Should().Be(2);

        var (activeOnly, activeCount) = await _repository.GetPagedListAsync(1, 10, "City A", true);
        activeCount.Should().Be(1);
        activeOnly.First().CampusCode.Should().Be("C1");
    }

    [Fact]
    public async Task ExistsCodeAsync_ShouldCheckCode()
    {
        var campus = new Campus { CampusId = 20, CampusCode = "DN", CampusName = "Da Nang", City = "Da Nang", IsActive = true };
        _context.Campuses.Add(campus);
        await _context.SaveChangesAsync();

        var exists = await _repository.ExistsCodeAsync("dn");
        exists.Should().BeTrue();

        var existsExcludingSelf = await _repository.ExistsCodeAsync("dn", excludeId: 20);
        existsExcludingSelf.Should().BeFalse();

        var notExists = await _repository.ExistsCodeAsync("QN");
        notExists.Should().BeFalse();
    }

    [Fact]
    public async Task Update_And_Delete_ShouldWork()
    {
        var campus = new Campus { CampusId = 30, CampusCode = "CT", CampusName = "Can Tho", City = "Can Tho", IsActive = true };
        _context.Campuses.Add(campus);
        await _context.SaveChangesAsync();

        campus.CampusName = "Can Tho Updated";
        _repository.Update(campus);
        await _repository.SaveChangesAsync();

        var updated = await _repository.GetByIdAsync(30);
        updated!.CampusName.Should().Be("Can Tho Updated");

        _repository.Delete(campus);
        await _repository.SaveChangesAsync();

        var deleted = await _repository.GetByIdAsync(30);
        deleted.Should().BeNull();
    }

    [Fact]
    public async Task HasLinkedAssociationsAsync_ShouldReturnTrueWhenCampusMajorExists()
    {
        var campus1 = new Campus { CampusId = 40, CampusCode = "C40", CampusName = "Campus 40", City = "City", IsActive = true };
        var campus2 = new Campus { CampusId = 41, CampusCode = "C41", CampusName = "Campus 41", City = "City", IsActive = true };
        var major = new Major { MajorId = 50, MajorCode = "SE", MajorName = "Software Engineering", IsActive = true };

        _context.Campuses.AddRange(campus1, campus2);
        _context.Majors.Add(major);
        _context.CampusMajors.Add(new CampusMajor { CampusMajorId = 1, CampusId = 40, MajorId = 50, IsActive = true });
        await _context.SaveChangesAsync();

        (await _repository.HasLinkedAssociationsAsync(40)).Should().BeTrue();
        (await _repository.HasLinkedAssociationsAsync(41)).Should().BeFalse();
    }
}
