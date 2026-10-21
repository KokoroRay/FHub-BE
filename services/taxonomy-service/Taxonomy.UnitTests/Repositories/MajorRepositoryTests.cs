using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Taxonomy.Domain.Entities;
using Taxonomy.Infrastructure.Persistence.Context;
using Taxonomy.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Taxonomy.UnitTests.Repositories;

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
    public async Task AddAsync_And_GetByIdAsync_ShouldWork()
    {
        var major = new Major
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Engineering",
            IsActive = true
        };

        await _repository.AddAsync(major);
        await _repository.SaveChangesAsync();

        var found = await _repository.GetByIdAsync(1);
        found.Should().NotBeNull();
        found!.MajorCode.Should().Be("SE");

        var notFound = await _repository.GetByIdAsync(999);
        notFound.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdWithRelationsAsync_ShouldReturnCampusAndSpecializations()
    {
        var campus = new Campus { CampusId = 1, CampusCode = "HN", CampusName = "Ha Noi Campus", City = "Ha Noi" };
        _context.Campuses.Add(campus);

        var major = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering", IsActive = true };
        _context.Majors.Add(major);

        var campusMajor = new CampusMajor { CampusId = 1, MajorId = 1, IsActive = true };
        _context.CampusMajors.Add(campusMajor);

        var spec = new Specialization { SpecializationId = 10, MajorId = 1, SpecializationCode = "SE_IS", SpecializationName = "Spec IS", IsActive = true };
        _context.Specializations.Add(spec);

        var curr = new Curriculum { CurriculumId = 20, SpecializationId = 10, CurriculumCode = "SE_2024", CurriculumName = "Curriculum 2024", IsActive = true };
        _context.Curricula.Add(curr);

        var course = new Course { CourseId = 30, CourseCode = "PRN211", CourseName = "C# .NET", IsActive = true };
        _context.Courses.Add(course);

        var currCourse = new CurriculumCourse { CurriculumCourseId = 40, CurriculumId = 20, CourseId = 30, SemesterNumber = 5, IsRequired = true };
        _context.CurriculumCourses.Add(currCourse);

        await _context.SaveChangesAsync();

        var result = await _repository.GetByIdWithRelationsAsync(1);
        result.Should().NotBeNull();
        result!.CampusMajors.Should().NotBeEmpty();
        result.Specializations.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetByCodeAsync_And_WithRelations_ShouldMatchNormalizedCode()
    {
        var major = new Major { MajorId = 2, MajorCode = "IA", MajorName = "Information Assurance", IsActive = true };
        _context.Majors.Add(major);
        await _context.SaveChangesAsync();

        var found = await _repository.GetByCodeAsync("ia");
        found.Should().NotBeNull();
        found!.MajorId.Should().Be(2);

        var foundRelations = await _repository.GetByCodeWithRelationsAsync("IA");
        foundRelations.Should().NotBeNull();
        foundRelations!.MajorCode.Should().Be("IA");

        var notFound = await _repository.GetByCodeAsync("NON_EXIST");
        notFound.Should().BeNull();
    }

    [Fact]
    public async Task GetPagedListAsync_ShouldFilterBySearchTermAndIsActive()
    {
        var m1 = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering", IsActive = true, CreatedAt = DateTime.UtcNow.AddMinutes(-10) };
        var m2 = new Major { MajorId = 2, MajorCode = "IA", MajorName = "Information Assurance", IsActive = false, CreatedAt = DateTime.UtcNow.AddMinutes(-5) };
        var m3 = new Major { MajorId = 3, MajorCode = "AI", MajorName = "Artificial Intelligence", IsActive = true, CreatedAt = DateTime.UtcNow };

        _context.Majors.AddRange(m1, m2, m3);
        await _context.SaveChangesAsync();

        // Filter active only
        var (activeItems, activeCount) = await _repository.GetPagedListAsync(1, 10, null, isActive: true);
        activeCount.Should().Be(2);

        // Search term
        var (searchItems, searchCount) = await _repository.GetPagedListAsync(1, 10, "Software", isActive: null);
        searchCount.Should().Be(1);
        searchItems.First().MajorCode.Should().Be("SE");
    }

    [Fact]
    public async Task ExistsCodeAsync_ShouldWorkCorrectly()
    {
        var major = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering" };
        _context.Majors.Add(major);
        await _context.SaveChangesAsync();

        var exists = await _repository.ExistsCodeAsync("se");
        exists.Should().BeTrue();

        var existsExcludingSelf = await _repository.ExistsCodeAsync("SE", excludeId: 1);
        existsExcludingSelf.Should().BeFalse();

        var notExists = await _repository.ExistsCodeAsync("UNKNOWN");
        notExists.Should().BeFalse();
    }

    [Fact]
    public async Task HasLinkedAssociationsAsync_ShouldDetectCampusMajorsSpecializationsAndCurricula()
    {
        var m1 = new Major { MajorId = 10, MajorCode = "M10", MajorName = "Major 10" };
        var m2 = new Major { MajorId = 20, MajorCode = "M20", MajorName = "Major 20" };
        var m3 = new Major { MajorId = 30, MajorCode = "M30", MajorName = "Major 30" };
        var mClean = new Major { MajorId = 40, MajorCode = "M40", MajorName = "Clean Major" };
        _context.Majors.AddRange(m1, m2, m3, mClean);

        // m1 has campus
        _context.CampusMajors.Add(new CampusMajor { CampusId = 1, MajorId = 10 });

        // m2 has specialization
        _context.Specializations.Add(new Specialization { SpecializationId = 21, MajorId = 20, SpecializationCode = "M20_S1", SpecializationName = "Spec 20" });

        // m3 has specialization and curriculum
        var s3 = new Specialization { SpecializationId = 31, MajorId = 30, SpecializationCode = "M30_S1", SpecializationName = "Spec 30" };
        _context.Specializations.Add(s3);
        _context.Curricula.Add(new Curriculum { CurriculumId = 32, SpecializationId = 31, CurriculumCode = "C30", CurriculumName = "Curr 30", Specialization = s3 });

        await _context.SaveChangesAsync();

        (await _repository.HasLinkedAssociationsAsync(10)).Should().BeTrue();
        (await _repository.HasLinkedAssociationsAsync(20)).Should().BeTrue();
        (await _repository.HasLinkedAssociationsAsync(30)).Should().BeTrue();
        (await _repository.HasLinkedAssociationsAsync(40)).Should().BeFalse();
    }

    [Fact]
    public async Task Update_And_Delete_ShouldModifyDatabase()
    {
        var major = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Before Update" };
        _context.Majors.Add(major);
        await _context.SaveChangesAsync();

        major.MajorName = "After Update";
        _repository.Update(major);
        await _repository.SaveChangesAsync();

        var updated = await _repository.GetByIdAsync(1);
        updated!.MajorName.Should().Be("After Update");

        _repository.Delete(major);
        await _repository.SaveChangesAsync();

        var deleted = await _repository.GetByIdAsync(1);
        deleted.Should().BeNull();
    }

    [Fact]
    public async Task AddCourseToCurriculumAsync_CreatesCurriculumAndCourseWhenMissing()
    {
        var major = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering" };
        _context.Majors.Add(major);
        await _context.SaveChangesAsync();

        await _repository.AddCourseToCurriculumAsync(
            majorId: 1,
            semesterNumber: 1,
            courseCode: "PRF192",
            courseTitle: "Programming Fundamentals",
            credits: 3,
            prerequisites: new List<string> { "MAE101" },
            isMandatory: true);

        // Course should be created
        var course = await _context.Courses.FirstOrDefaultAsync(c => c.CourseCode == "PRF192");
        course.Should().NotBeNull();
        course!.CreditCount.Should().Be(3);

        // Curriculum course link should exist
        var link = await _context.CurriculumCourses.FirstOrDefaultAsync(cc => cc.CourseId == course.CourseId);
        link.Should().NotBeNull();
        link!.SemesterNumber.Should().Be(1);
        link.IsRequired.Should().BeTrue();

        // Adding same course again to different semester should update existing link
        await _repository.AddCourseToCurriculumAsync(
            majorId: 1,
            semesterNumber: 2,
            courseCode: "PRF192",
            courseTitle: "Programming Fundamentals Updated",
            credits: 3,
            prerequisites: null,
            isMandatory: false);

        var updatedLink = await _context.CurriculumCourses.FirstOrDefaultAsync(cc => cc.CourseId == course.CourseId);
        updatedLink!.SemesterNumber.Should().Be(2);
        updatedLink.IsRequired.Should().BeFalse();
    }

    [Fact]
    public async Task RemoveCourseFromCurriculumAsync_ShouldRemoveLinkWhenExists()
    {
        var major = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering" };
        _context.Majors.Add(major);

        var spec = new Specialization { SpecializationId = 10, MajorId = 1, SpecializationCode = "SE_STD", SpecializationName = "Spec" };
        _context.Specializations.Add(spec);

        var curr = new Curriculum { CurriculumId = 20, SpecializationId = 10, CurriculumCode = "SE_ROAD", CurriculumName = "Roadmap", Specialization = spec };
        _context.Curricula.Add(curr);

        var course = new Course { CourseId = 30, CourseCode = "PRN211", CourseName = ".NET" };
        _context.Courses.Add(course);

        var cc = new CurriculumCourse { CurriculumCourseId = 40, CurriculumId = 20, CourseId = 30, SemesterNumber = 5 };
        _context.CurriculumCourses.Add(cc);

        await _context.SaveChangesAsync();

        var removed = await _repository.RemoveCourseFromCurriculumAsync(1, 5, "PRN211");
        removed.Should().BeTrue();

        var notFound = await _repository.RemoveCourseFromCurriculumAsync(1, 5, "UNKNOWN");
        notFound.Should().BeFalse();

        var noCurriculum = await _repository.RemoveCourseFromCurriculumAsync(999, 5, "PRN211");
        noCurriculum.Should().BeFalse();
    }
}
