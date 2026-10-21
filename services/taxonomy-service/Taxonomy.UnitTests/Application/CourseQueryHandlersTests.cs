using FluentAssertions;
using Moq;
using Taxonomy.Application.DTOs.Courses;
using Taxonomy.Application.Features.Queries.Courses;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Xunit;

namespace Taxonomy.UnitTests.Application;

public class CourseQueryHandlersTests
{
    private readonly Mock<ICourseNodeRepository> _repositoryMock;

    public CourseQueryHandlersTests()
    {
        _repositoryMock = new Mock<ICourseNodeRepository>();
    }

    [Fact]
    public async Task GetCourseById_InvalidId_ShouldThrowValidationException()
    {
        var handler = new GetCourseByIdQueryHandler(_repositoryMock.Object);
        var query = new GetCourseByIdQuery(0);

        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(query, CancellationToken.None));
    }

    [Fact]
    public async Task GetCourseById_NotFound_ShouldThrowNotFoundException()
    {
        _repositoryMock.Setup(r => r.GetByIdWithDetailsAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseNode?)null);

        var handler = new GetCourseByIdQueryHandler(_repositoryMock.Object);
        var query = new GetCourseByIdQuery(999);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(query, CancellationToken.None));
    }

    [Fact]
    public async Task GetCourseById_Found_WithFollowersAndCurricula_ShouldReturnCompleteDto()
    {
        var courseNode = new CourseNode
        {
            CourseNodeId = 10,
            CourseCode = "SWP391",
            CourseName = "Software Development Project",
            Description = "Capstone",
            CreditCount = 3,
            IsActive = true,
            CourseFollowers = new List<CourseFollower>
            {
                new() { UserId = 42, UnfollowedAt = null },
                new() { UserId = 43, UnfollowedAt = DateTime.UtcNow } // unfollowed
            },
            CourseTags = new List<CourseTag>
            {
                new() { SemanticTag = new SemanticTag { TagName = "Project" } }
            },
            CurriculumCourses = new List<CurriculumCourse>
            {
                new()
                {
                    CurriculumId = 1,
                    SemesterNumber = 5,
                    IsRequired = true,
                    Curriculum = new Curriculum
                    {
                        CurriculumCode = "SE_2024",
                        CurriculumName = "SE Curriculum",
                        SpecializationId = 2,
                        Specialization = new Specialization
                        {
                            SpecializationCode = "SE_IS",
                            SpecializationName = "Information Systems",
                            MajorId = 1,
                            Major = new Major { MajorCode = "SE", MajorName = "Software Engineering" }
                        }
                    }
                }
            }
        };

        _repositoryMock.Setup(r => r.GetByIdWithDetailsAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(courseNode);

        var handler = new GetCourseByIdQueryHandler(_repositoryMock.Object);
        var query = new GetCourseByIdQuery(10, CurrentUserId: 42);

        var result = await handler.Handle(query, CancellationToken.None);

        result.Should().NotBeNull();
        result.CourseCode.Should().Be("SWP391");
        result.FollowersCount.Should().Be(1);
        result.IsFollowing.Should().BeTrue();
        result.Tags.Should().Contain("Project");
        result.Curricula.Should().HaveCount(1);
        result.Curricula.First().CurriculumCode.Should().Be("SE_2024");
        result.Curricula.First().MajorCode.Should().Be("SE");
    }

    [Fact]
    public async Task GetCourses_ValidFilter_ShouldReturnPagedResult()
    {
        var courses = new List<CourseNode>
        {
            new()
            {
                CourseNodeId = 1,
                CourseCode = "PRN211",
                CourseName = "Basic .NET",
                CreditCount = 3,
                IsActive = true,
                CourseTags = new List<CourseTag>
                {
                    new() { SemanticTag = new SemanticTag { TagName = "Dotnet" } }
                }
            }
        };

        var followersCounts = new Dictionary<long, int> { { 1, 5 } };
        var followedIds = new HashSet<long> { 1 };

        _repositoryMock.Setup(r => r.GetPagedWithFiltersAsync(
            "PRN", null, null, null, null, null, true, 42, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync((courses, 1, followersCounts, followedIds));

        var handler = new GetCoursesQueryHandler(_repositoryMock.Object);
        var query = new GetCoursesQuery(
            SearchTerm: "PRN",
            IsActive: true,
            PageNumber: 1,
            PageSize: 20,
            CurrentUserId: 42
        );

        var result = await handler.Handle(query, CancellationToken.None);

        result.Should().NotBeNull();
        result.TotalCount.Should().Be(1);
        result.Items.Should().HaveCount(1);
        result.Items.First().CourseCode.Should().Be("PRN211");
        result.Items.First().IsFollowing.Should().BeTrue();
        result.Items.First().FollowersCount.Should().Be(5);
        result.Items.First().Tags.Should().Contain("Dotnet");
    }
}
