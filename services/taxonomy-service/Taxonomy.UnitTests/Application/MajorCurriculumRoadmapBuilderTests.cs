using FluentAssertions;
using Taxonomy.Application.Features.Majors;
using Taxonomy.Domain.Entities;
using Xunit;

namespace Taxonomy.UnitTests.Application;

public class MajorCurriculumRoadmapBuilderTests
{
    [Theory]
    [InlineData("SE", "Kỹ thuật phần mềm")]
    [InlineData("IA", "An toàn thông tin")]
    [InlineData("IS", "Hệ thống thông tin")]
    [InlineData("AI", "Trí tuệ nhân tạo")]
    [InlineData("GD", "Thiết kế mỹ thuật số")]
    [InlineData("OTHER", "Custom Major")]
    public void BuildDetailDto_ShouldMapMetadataCorrectlyForCodes(string code, string expectedVnName)
    {
        var major = new Major
        {
            MajorId = 1,
            MajorCode = code,
            MajorName = "Custom Major",
            Description = "Major Description",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var result = MajorCurriculumRoadmapBuilder.BuildDetailDto(major);

        result.Should().NotBeNull();
        result.VietnameseName.Should().Be(expectedVnName);
        result.DurationSemesters.Should().Be(9);
        result.CurriculumRoadmap.Should().HaveCount(9);
    }

    [Fact]
    public void BuildDetailDto_WithLinkedCampusAndCurriculaCourses_ShouldMapProperly()
    {
        var campus = new Campus { CampusId = 1, CampusCode = "HN", CampusName = "Ha Noi", City = "Ha Noi", IsActive = true };
        var major = new Major
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Engineering",
            CampusMajors = new List<CampusMajor>
            {
                new() { CampusId = 1, Campus = campus, IsActive = true },
                new() { CampusId = 2, Campus = null!, IsActive = false }
            },
            Curricula = new List<Curriculum>
            {
                new()
                {
                    CurriculumId = 10,
                    CurriculumCode = "CURR_1",
                    CurriculumName = "Curriculum 1",
                    IsActive = true,
                    CurriculumCourses = new List<CurriculumCourse>
                    {
                        new()
                        {
                            CurriculumCourseId = 1,
                            SemesterNumber = 1,
                            DisplayOrder = 1,
                            IsRequired = true,
                            CourseNode = new CourseNode
                            {
                                CourseNodeId = 101,
                                CourseCode = "PRF192",
                                CourseName = "Programming Fundamentals",
                                Description = "[Prereq: MAE101, CSI104]",
                                CreditCount = 3
                            }
                        },
                        new()
                        {
                            CurriculumCourseId = 2,
                            SemesterNumber = 2,
                            DisplayOrder = 2,
                            IsRequired = false,
                            CourseNode = new CourseNode
                            {
                                CourseNodeId = 102,
                                CourseCode = "PRO192",
                                CourseName = "OOP Java",
                                Description = "No prereq info in description",
                                CreditCount = null
                            }
                        }
                    }
                }
            }
        };

        var dto = MajorCurriculumRoadmapBuilder.BuildDetailDto(major);

        dto.LinkedCampusesCount.Should().Be(1);
        dto.LinkedCurriculaCount.Should().Be(1);
        var sem1 = dto.CurriculumRoadmap.First(s => s.Semester == 1);
        sem1.Courses.Should().HaveCount(1);
        sem1.Courses[0].Prerequisites.Should().Contain("MAE101");
        sem1.Courses[0].Prerequisites.Should().Contain("CSI104");

        var sem2 = dto.CurriculumRoadmap.First(s => s.Semester == 2);
        sem2.Courses.Should().HaveCount(1);
        sem2.Courses[0].Credits.Should().Be(3); // default credit when null
        sem2.Courses[0].Prerequisites.Should().BeEmpty();
    }
}
