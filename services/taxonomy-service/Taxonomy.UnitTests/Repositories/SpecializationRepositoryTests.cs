using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Taxonomy.Domain.Entities;
using Taxonomy.Infrastructure.Persistence.Context;
using Taxonomy.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Taxonomy.UnitTests.Repositories;

public class SpecializationRepositoryTests : IDisposable
{
    private readonly TaxonomyDbContext _context;
    private readonly SpecializationRepository _repository;

    public SpecializationRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<TaxonomyDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new TaxonomyDbContext(options);
        _repository = new SpecializationRepository(_context);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    [Fact]
    public async Task AddAsync_And_GetByIdAsync_ShouldWorkProperly()
    {
        var major = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering", IsActive = true };
        _context.Majors.Add(major);
        await _context.SaveChangesAsync();

        var spec = new Specialization
        {
            SpecializationId = 10,
            MajorId = 1,
            SpecializationCode = "SE_IS",
            SpecializationName = "Information Systems",
            IsActive = true
        };

        await _repository.AddAsync(spec);
        await _repository.SaveChangesAsync();

        var retrieved = await _repository.GetByIdAsync(10);
        retrieved.Should().NotBeNull();
        retrieved!.SpecializationCode.Should().Be("SE_IS");
        retrieved.Major.Should().NotBeNull();
        retrieved.Major!.MajorCode.Should().Be("SE");
    }

    [Fact]
    public async Task GetByIdWithRelationsAsync_ShouldIncludeCurricula()
    {
        var major = new Major { MajorId = 2, MajorCode = "IA", MajorName = "Information Assurance", IsActive = true };
        _context.Majors.Add(major);

        var spec = new Specialization
        {
            SpecializationId = 20,
            MajorId = 2,
            SpecializationCode = "IA_SEC",
            SpecializationName = "Cyber Security",
            IsActive = true
        };
        _context.Specializations.Add(spec);

        var curriculum = new Curriculum
        {
            CurriculumId = 100,
            CurriculumCode = "IA_SEC_2024",
            CurriculumName = "Sec Curriculum",
            SpecializationId = 20,
            IsActive = true,
            CurriculumCourses = new List<CurriculumCourse>()
        };
        _context.Curricula.Add(curriculum);
        await _context.SaveChangesAsync();

        var result = await _repository.GetByIdWithRelationsAsync(20);
        result.Should().NotBeNull();
        result!.Curricula.Should().HaveCount(1);
        result.Curricula.First().CurriculumCode.Should().Be("IA_SEC_2024");
    }

    [Fact]
    public async Task GetByCodeAsync_ShouldMatchNormalizedCode()
    {
        var major = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering", IsActive = true };
        _context.Majors.Add(major);
        var spec = new Specialization
        {
            SpecializationId = 30,
            MajorId = 1,
            SpecializationCode = "SE_AI",
            SpecializationName = "AI Specialization",
            IsActive = true
        };
        _context.Specializations.Add(spec);
        await _context.SaveChangesAsync();

        var found = await _repository.GetByCodeAsync(1, "se_ai");
        found.Should().NotBeNull();
        found!.SpecializationId.Should().Be(30);

        var notFound = await _repository.GetByCodeAsync(1, "NON_EXIST");
        notFound.Should().BeNull();
    }

    [Fact]
    public async Task ExistsCodeAsync_ShouldCheckUniquenessCorrectly()
    {
        var major = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering", IsActive = true };
        _context.Majors.Add(major);
        var spec = new Specialization
        {
            SpecializationId = 40,
            MajorId = 1,
            SpecializationCode = "SE_CLOUD",
            SpecializationName = "Cloud Computing",
            IsActive = true
        };
        _context.Specializations.Add(spec);
        await _context.SaveChangesAsync();

        var exists = await _repository.ExistsCodeAsync(1, "se_cloud");
        exists.Should().BeTrue();

        // Exclude current ID -> should be false
        var existsExcludingSelf = await _repository.ExistsCodeAsync(1, "se_cloud", excludeId: 40);
        existsExcludingSelf.Should().BeFalse();

        var notExists = await _repository.ExistsCodeAsync(1, "SE_MOBILE");
        notExists.Should().BeFalse();
    }

    [Fact]
    public async Task HasLinkedCurriculaAsync_ShouldDetectCurricula()
    {
        var major = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering", IsActive = true };
        _context.Majors.Add(major);
        var spec = new Specialization
        {
            SpecializationId = 50,
            MajorId = 1,
            SpecializationCode = "SE_TEST",
            SpecializationName = "Testing Track",
            IsActive = true
        };
        _context.Specializations.Add(spec);

        var curr = new Curriculum
        {
            CurriculumId = 200,
            CurriculumCode = "CURR_50",
            CurriculumName = "Curriculum 50",
            SpecializationId = 50,
            IsActive = true
        };
        _context.Curricula.Add(curr);
        await _context.SaveChangesAsync();

        var hasLinked = await _repository.HasLinkedCurriculaAsync(50);
        hasLinked.Should().BeTrue();

        var unlinked = await _repository.HasLinkedCurriculaAsync(999);
        unlinked.Should().BeFalse();
    }

    [Fact]
    public async Task GetPagedListAsync_Filters_ShouldReturnCorrectItems()
    {
        var m1 = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering", IsActive = true };
        var m2 = new Major { MajorId = 2, MajorCode = "IA", MajorName = "Information Assurance", IsActive = true };
        _context.Majors.AddRange(m1, m2);

        var s1 = new Specialization { SpecializationId = 61, MajorId = 1, SpecializationCode = "S1", SpecializationName = "Spec 1", IsActive = true, CreatedAt = DateTime.UtcNow.AddMinutes(-10) };
        var s2 = new Specialization { SpecializationId = 62, MajorId = 1, SpecializationCode = "S2", SpecializationName = "Spec 2", IsActive = false, CreatedAt = DateTime.UtcNow.AddMinutes(-5) };
        var s3 = new Specialization { SpecializationId = 63, MajorId = 2, SpecializationCode = "S3", SpecializationName = "Spec 3", IsActive = true, CreatedAt = DateTime.UtcNow };

        _context.Specializations.AddRange(s1, s2, s3);
        await _context.SaveChangesAsync();

        var (items, count) = await _repository.GetPagedListAsync(pageNumber: 1, pageSize: 10, searchTerm: null, majorId: 1, isActive: true);
        count.Should().Be(1);
        items.First().SpecializationId.Should().Be(61);
    }

    [Fact]
    public async Task Update_And_Delete_ShouldModifyDatabase()
    {
        var major = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering", IsActive = true };
        _context.Majors.Add(major);

        var spec = new Specialization
        {
            SpecializationId = 70,
            MajorId = 1,
            SpecializationCode = "SE_UPD",
            SpecializationName = "Before Update",
            IsActive = true
        };
        _context.Specializations.Add(spec);
        await _context.SaveChangesAsync();

        // Update
        spec.SpecializationName = "After Update";
        _repository.Update(spec);
        await _repository.SaveChangesAsync();

        var updated = await _repository.GetByIdAsync(70);
        updated.Should().NotBeNull();
        updated!.SpecializationName.Should().Be("After Update");

        // Delete
        _repository.Delete(spec);
        await _repository.SaveChangesAsync();

        var deleted = await _repository.GetByIdAsync(70);
        deleted.Should().BeNull();
    }
}
