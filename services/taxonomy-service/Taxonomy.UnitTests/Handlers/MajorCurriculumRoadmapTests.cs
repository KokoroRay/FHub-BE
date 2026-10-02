using Moq;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Application.Features.Majors;
using Taxonomy.Application.Features.Majors.Commands.AddCourseToSemester;
using Taxonomy.Application.Features.Majors.Commands.RemoveCourseFromSemester;
using Taxonomy.Application.Features.Majors.Queries.GetMajorByCode;
using Taxonomy.Application.Features.Majors.Queries.GetMajorById;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;
using Xunit;

namespace Taxonomy.UnitTests.Handlers;

public class MajorCurriculumRoadmapTests
{
    private readonly Mock<IMajorRepository> _majorRepoMock;

    public MajorCurriculumRoadmapTests()
    {
        _majorRepoMock = new Mock<IMajorRepository>();
    }

    [Fact]
    public void BuildDetailDto_WithSoftwareEngineeringMajor_Generates9SemestersAndPrerequisites()
    {
        // Arrange
        var major = new Major
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Engineering",
            Description = "ABET accredited program",
            IsActive = true
        };

        // Act
        var result = MajorCurriculumRoadmapBuilder.BuildDetailDto(major);

        // Assert
        Assert.Equal(1, result.MajorId);
        Assert.Equal("SE", result.MajorCode);
        Assert.Equal("Kỹ thuật phần mềm", result.VietnameseName);
        Assert.Equal("TS. Kiều Trọng Khánh", result.HeadOfDepartment);
        Assert.Equal(144, result.TotalCreditsRequired);
        Assert.Equal(9, result.DurationSemesters);
        Assert.Equal(9, result.CurriculumRoadmap.Count);

        // Semester 1 check
        var sem1 = result.CurriculumRoadmap.First(s => s.Semester == 1);
        Assert.Contains(sem1.Courses, c => c.Code == "PRF192");

        // Semester 5 check (.NET Track with prerequisites)
        var sem5 = result.CurriculumRoadmap.First(s => s.Semester == 5);
        var prn211 = sem5.Courses.FirstOrDefault(c => c.Code == "PRN211");
        Assert.NotNull(prn211);
        Assert.Contains("PRO192", prn211.Prerequisites);
        Assert.Contains("DBI202", prn211.Prerequisites);

        // Semester 6 OJT check
        var sem6 = result.CurriculumRoadmap.First(s => s.Semester == 6);
        Assert.Contains(sem6.Courses, c => c.Code == "OJT401");

        // Semester 9 Capstone check
        var sem9 = result.CurriculumRoadmap.First(s => s.Semester == 9);
        Assert.Contains(sem9.Courses, c => c.Code == "CAP501");
    }

    [Fact]
    public async Task GetMajorByCode_WhenExists_ReturnsDetailedMatrix()
    {
        // Arrange
        var major = new Major
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Engineering",
            IsActive = true
        };

        _majorRepoMock
            .Setup(r => r.GetByCodeWithRelationsAsync("SE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(major);

        var handler = new GetMajorByCodeQueryHandler(_majorRepoMock.Object);

        // Act
        var result = await handler.Handle(new GetMajorByCodeQuery("SE"), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("SE", result.MajorCode);
        Assert.Equal(9, result.CurriculumRoadmap.Count);
    }

    [Fact]
    public async Task GetMajorByCode_WhenNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _majorRepoMock
            .Setup(r => r.GetByCodeWithRelationsAsync("UNKNOWN", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Major?)null);

        var handler = new GetMajorByCodeQueryHandler(_majorRepoMock.Object);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetMajorByCodeQuery("UNKNOWN"), CancellationToken.None));
    }

    [Fact]
    public async Task AddCourseToSemester_WhenValid_CallsRepositoryAndReturnsRoadmap()
    {
        // Arrange
        var major = new Major
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Engineering",
            IsActive = true
        };

        _majorRepoMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(major);

        _majorRepoMock
            .Setup(r => r.GetByIdWithRelationsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(major);

        var handler = new AddCourseToSemesterCommandHandler(_majorRepoMock.Object);
        var command = new AddCourseToSemesterCommand(1, 5, "PRN231", "Building Web API with .NET", 3, new List<string> { "PRN211" }, true);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        _majorRepoMock.Verify(r => r.AddCourseToCurriculumAsync(
            1, 5, "PRN231", "Building Web API with .NET", 3, It.IsAny<List<string>>(), true, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RemoveCourseFromSemester_WhenSuccessful_ReturnsUpdatedRoadmap()
    {
        // Arrange
        var major = new Major
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Engineering",
            IsActive = true
        };

        _majorRepoMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(major);

        _majorRepoMock
            .Setup(r => r.RemoveCourseFromCurriculumAsync(1, 5, "PRN231", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _majorRepoMock
            .Setup(r => r.GetByIdWithRelationsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(major);

        var handler = new RemoveCourseFromSemesterCommandHandler(_majorRepoMock.Object);

        // Act
        var result = await handler.Handle(new RemoveCourseFromSemesterCommand(1, 5, "PRN231"), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        _majorRepoMock.Verify(r => r.RemoveCourseFromCurriculumAsync(1, 5, "PRN231", It.IsAny<CancellationToken>()), Times.Once);
    }
}
