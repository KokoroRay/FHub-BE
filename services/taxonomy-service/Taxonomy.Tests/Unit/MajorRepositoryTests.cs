using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Taxonomy.Domain.Entities;
using Taxonomy.Infrastructure.Persistence.Context;
using Taxonomy.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Taxonomy.Tests.Unit;

public class MajorRepositoryTests : IDisposable
{
    private readonly TaxonomyDbContext _context;
    private readonly MajorRepository _repository;

    public MajorRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<TaxonomyDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new TaxonomyDbContext(options);
        _repository = new MajorRepository(_context);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    [Fact]
    public async Task AddAsync_ShouldAddMajorToDatabase()
    {
        // Arrange
        var major = new Major
        {
            MajorCode = "SE",
            MajorName = "Software Engineering",
            Description = "SE Major",
            IsActive = true
        };

        // Act
        await _repository.AddAsync(major);
        await _repository.SaveChangesAsync();

        // Assert
        var found = await _context.Majors.FirstOrDefaultAsync(m => m.MajorCode == "SE");
        found.Should().NotBeNull();
        found!.MajorName.Should().Be("Software Engineering");
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnCorrectMajor()
    {
        // Arrange
        var major = new Major
        {
            MajorCode = "IA",
            MajorName = "Information Assurance",
            IsActive = true
        };
        _context.Majors.Add(major);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(major.MajorId);

        // Assert
        result.Should().NotBeNull();
        result!.MajorCode.Should().Be("IA");
    }

    [Fact]
    public async Task GetByIdWithRelationsAsync_ShouldIncludeCampusesAndCurricula()
    {
        // Arrange
        var major = new Major
        {
            MajorCode = "AI",
            MajorName = "Artificial Intelligence",
            IsActive = true
        };
        _context.Majors.Add(major);

        var campus = new Campus
        {
            CampusCode = "HN",
            CampusName = "Hoa Lac",
            City = "Ha Noi",
            IsActive = true
        };
        _context.Campuses.Add(campus);
        await _context.SaveChangesAsync();

        var campusMajor = new CampusMajor
        {
            MajorId = major.MajorId,
            CampusId = campus.CampusId,
            IsActive = true
        };
        _context.CampusMajors.Add(campusMajor);

        var specialization = new Specialization
        {
            SpecializationCode = "AI_SPEC",
            SpecializationName = "AI Specialization",
            MajorId = major.MajorId,
            IsActive = true
        };
        _context.Specializations.Add(specialization);
        await _context.SaveChangesAsync();

        var curriculum = new Curriculum
        {
            CurriculumCode = "AI_K18",
            CurriculumName = "AI Curriculum 2024",
            SpecializationId = specialization.SpecializationId,
            IsActive = true
        };
        _context.Curricula.Add(curriculum);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdWithRelationsAsync(major.MajorId);

        // Assert
        result.Should().NotBeNull();
        result!.CampusMajors.Should().HaveCount(1);
        result.Curricula.Should().HaveCount(1);
        result.CampusMajors.First().Campus.CampusCode.Should().Be("HN");
    }

    [Fact]
    public async Task ExistsCodeAsync_ShouldDetectDuplicates()
    {
        // Arrange
        var major = new Major
        {
            MajorCode = "GD",
            MajorName = "Graphic Design",
            IsActive = true
        };
        _context.Majors.Add(major);
        await _context.SaveChangesAsync();

        // Act
        var existsExact = await _repository.ExistsCodeAsync("GD");
        var existsLower = await _repository.ExistsCodeAsync("gd");
        var existsExcludeSelf = await _repository.ExistsCodeAsync("GD", major.MajorId);
        var notFound = await _repository.ExistsCodeAsync("UNKNOWN");

        // Assert
        existsExact.Should().BeTrue();
        existsLower.Should().BeTrue();
        existsExcludeSelf.Should().BeFalse();
        notFound.Should().BeFalse();
    }

    [Fact]
    public async Task HasLinkedAssociationsAsync_ShouldDetectLinkedEntities()
    {
        // Arrange
        var majorLinkedCampus = new Major { MajorCode = "M1", MajorName = "Major 1", IsActive = true };
        var majorLinkedCurriculum = new Major { MajorCode = "M2", MajorName = "Major 2", IsActive = true };
        var majorUnlinked = new Major { MajorCode = "M3", MajorName = "Major 3", IsActive = true };
        var campus = new Campus { CampusCode = "C1", CampusName = "Campus 1", City = "City", IsActive = true };

        _context.Majors.AddRange(majorLinkedCampus, majorLinkedCurriculum, majorUnlinked);
        _context.Campuses.Add(campus);
        await _context.SaveChangesAsync();

        var specLinked = new Specialization
        {
            MajorId = majorLinkedCurriculum.MajorId,
            SpecializationCode = "SPEC_1",
            SpecializationName = "Spec 1",
            IsActive = true
        };
        _context.Specializations.Add(specLinked);
        await _context.SaveChangesAsync();

        _context.CampusMajors.Add(new CampusMajor { MajorId = majorLinkedCampus.MajorId, CampusId = campus.CampusId, IsActive = true });
        _context.Curricula.Add(new Curriculum { SpecializationId = specLinked.SpecializationId, CurriculumCode = "CURR_1", CurriculumName = "Name", IsActive = true });
        await _context.SaveChangesAsync();

        // Act
        var linked1 = await _repository.HasLinkedAssociationsAsync(majorLinkedCampus.MajorId);
        var linked2 = await _repository.HasLinkedAssociationsAsync(majorLinkedCurriculum.MajorId);
        var linked3 = await _repository.HasLinkedAssociationsAsync(majorUnlinked.MajorId);

        // Assert
        linked1.Should().BeTrue();
        linked2.Should().BeTrue();
        linked3.Should().BeFalse();
    }

    [Fact]
    public async Task GetPagedListAsync_ShouldFilterAndPaginateCorrectly()
    {
        // Arrange
        _context.Majors.AddRange(
            new Major { MajorCode = "SE", MajorName = "Software Engineering", IsActive = true },
            new Major { MajorCode = "SS", MajorName = "Software Systems", IsActive = false },
            new Major { MajorCode = "IA", MajorName = "Information Assurance", IsActive = true }
        );
        await _context.SaveChangesAsync();

        // Act - Search "Software"
        var (searchItems, searchTotal) = await _repository.GetPagedListAsync(1, 10, "Software", null);
        // Act - Filter Active Only
        var (activeItems, activeTotal) = await _repository.GetPagedListAsync(1, 10, null, true);
        // Act - Paging
        var (pagedItems, pagedTotal) = await _repository.GetPagedListAsync(1, 1, null, null);

        // Assert
        searchTotal.Should().Be(2);
        searchItems.Should().HaveCount(2);

        activeTotal.Should().Be(2);
        activeItems.All(m => m.IsActive).Should().BeTrue();

        pagedTotal.Should().Be(3);
        pagedItems.Should().HaveCount(1);
    }

    [Fact]
    public async Task Remove_ShouldDeleteMajor()
    {
        // Arrange
        var major = new Major { MajorCode = "DEL", MajorName = "To Delete", IsActive = true };
        _context.Majors.Add(major);
        await _context.SaveChangesAsync();

        // Act
        _repository.Delete(major);
        await _repository.SaveChangesAsync();

        // Assert
        var found = await _context.Majors.FindAsync(major.MajorId);
        found.Should().BeNull();
    }
}
