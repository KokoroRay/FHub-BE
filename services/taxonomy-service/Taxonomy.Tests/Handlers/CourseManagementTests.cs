using Moq;
using Taxonomy.Application.DTOs.Courses;
using Taxonomy.Application.Features.Commands.Courses;
using Taxonomy.Application.Features.Queries.Courses;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Xunit;

namespace Taxonomy.Tests.Handlers;

public class CourseManagementTests
{
    private readonly Mock<ICourseNodeRepository> _repoMock;

    public CourseManagementTests()
    {
        _repoMock = new Mock<ICourseNodeRepository>();
    }

    [Fact]
    public async Task CreateCourse_ValidCode_Success()
    {
        var handler = new CreateCourseCommandHandler(_repoMock.Object);
        var command = new CreateCourseCommand("SSL101C", "Soft Skills", "Description", 3, 1);

        _repoMock.Setup(r => r.ExistsByCourseCodeAsync("SSL101C", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
            
        _repoMock.Setup(r => r.AddAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CourseNode { CourseNodeId = 1, CourseCode = "SSL101C", CourseName = "Soft Skills" });

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("SSL101C", result.CourseCode);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()), Times.Once);
        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateCourse_InvalidCodeRegex_ThrowsValidationException()
    {
        var handler = new CreateCourseCommandHandler(_repoMock.Object);
        var command = new CreateCourseCommand("S101", "Soft Skills", null, null, 1);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("không hợp lệ", ex.Message);
    }

    [Fact]
    public async Task CreateCourse_DuplicateCode_ThrowsConflictException()
    {
        var handler = new CreateCourseCommandHandler(_repoMock.Object);
        var command = new CreateCourseCommand("SSL101", "Soft Skills", null, null, 1);

        _repoMock.Setup(r => r.ExistsByCourseCodeAsync("SSL101", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateCourse_NotFound_ThrowsNotFoundException()
    {
        var handler = new UpdateCourseCommandHandler(_repoMock.Object);
        var command = new UpdateCourseCommand(1, "SSL101", "Soft Skills", null, null, true, 1);

        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseNode?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateCourse_Valid_Success()
    {
        var handler = new UpdateCourseCommandHandler(_repoMock.Object);
        var command = new UpdateCourseCommand(1, "SSL102", "Soft Skills Updated", null, null, true, 1);
        
        var existing = new CourseNode { CourseNodeId = 1, CourseCode = "SSL101", CourseName = "Old" };

        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
            
        _repoMock.Setup(r => r.ExistsByCourseCodeAsync("SSL102", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false); // No conflict for new code

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Equal("SSL102", result.CourseCode);
        Assert.Equal("Soft Skills Updated", existing.CourseName);
        _repoMock.Verify(r => r.UpdateAsync(existing, It.IsAny<CancellationToken>()), Times.Once);
        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteCourse_Valid_SetsIsActiveToFalse()
    {
        var handler = new DeleteCourseCommandHandler(_repoMock.Object);
        var command = new DeleteCourseCommand(1, 1);
        
        var existing = new CourseNode { CourseNodeId = 1, IsActive = true };

        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.False(existing.IsActive);
        _repoMock.Verify(r => r.UpdateAsync(existing, It.IsAny<CancellationToken>()), Times.Once);
        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetCoursesQuery_ReturnsPagedResult()
    {
        var handler = new GetCoursesQueryHandler(_repoMock.Object);
        var query = new GetCoursesQuery(null, true, 1, 10);
        
        var mockList = new List<CourseNode> { new CourseNode { CourseNodeId = 1, CourseCode = "SSL101", IsActive = true } };
        _repoMock.Setup(r => r.GetPagedWithFiltersAsync(null, null, null, null, null, null, true, null, 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((mockList, 1, new Dictionary<long, int>(), new HashSet<long>()));

        var result = await handler.Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Single(result.Items);
        Assert.Equal(1, result.TotalCount);
        Assert.Equal("SSL101", result.Items[0].CourseCode);
    }

    [Fact]
    public async Task GetCoursesQuery_WithStudentFilters_ComputesFollowStatusAndTags()
    {
        var handler = new GetCoursesQueryHandler(_repoMock.Object);
        var query = new GetCoursesQuery(
            SearchTerm: "PRN",
            IsActive: true,
            PageNumber: 1,
            PageSize: 10,
            CampusId: 1,
            MajorId: 2,
            SemesterNumber: 5,
            TagId: 10,
            TagName: "csharp",
            CurrentUserId: 100
        );

        var semanticTag = new SemanticTag { SemanticTagId = 10, TagName = "csharp" };
        var course = new CourseNode
        {
            CourseNodeId = 5,
            CourseCode = "PRN211",
            CourseName = "Basic Cross-Platform Application Programming With .NET",
            CreditCount = 3,
            IsActive = true,
            CourseTags = new List<CourseTag>
            {
                new CourseTag { CourseId = 5, SemanticTagId = 10, SemanticTag = semanticTag }
            }
        };

        var mockList = new List<CourseNode> { course };
        var followersCounts = new Dictionary<long, int> { { 5, 42 } };
        var followedIds = new HashSet<long> { 5 };

        _repoMock.Setup(r => r.GetPagedWithFiltersAsync("PRN", 1, 2, 5, 10, "csharp", true, 100, 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((mockList, 1, followersCounts, followedIds));

        var result = await handler.Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Single(result.Items);
        var item = result.Items[0];
        Assert.Equal("PRN211", item.CourseCode);
        Assert.True(item.IsFollowing);
        Assert.Equal(42, item.FollowersCount);
        Assert.Single(item.Tags);
        Assert.Equal("csharp", item.Tags[0]);
    }

    [Fact]
    public async Task GetCourseByIdQuery_ReturnsDetailedCourseWithCurriculaAndFollowStatus()
    {
        var handler = new GetCourseByIdQueryHandler(_repoMock.Object);
        var query = new GetCourseByIdQuery(CourseId: 5, CurrentUserId: 100);

        var semanticTag = new SemanticTag { SemanticTagId = 10, TagName = "dotnet" };
        var major = new Major { MajorId = 1, MajorCode = "SE", MajorName = "Software Engineering" };
        var spec = new Specialization { SpecializationId = 2, SpecializationCode = "SE", SpecializationName = "Software Engineering", Major = major };
        var curr = new Curriculum { CurriculumId = 3, CurriculumCode = "SE_2024", CurriculumName = "Software Engineering 2024", Specialization = spec };

        var course = new CourseNode
        {
            CourseNodeId = 5,
            CourseCode = "PRN211",
            CourseName = "Basic Cross-Platform Application Programming With .NET",
            Description = "Syllabus description for PRN211",
            CreditCount = 3,
            IsActive = true,
            CourseTags = new List<CourseTag>
            {
                new CourseTag { CourseId = 5, SemanticTagId = 10, SemanticTag = semanticTag }
            },
            CurriculumCourses = new List<CurriculumCourse>
            {
                new CurriculumCourse { CurriculumCourseId = 1, CourseId = 5, CurriculumId = 3, Curriculum = curr, SemesterNumber = 5, IsRequired = true }
            },
            CourseFollowers = new List<CourseFollower>
            {
                new CourseFollower { CourseFollowerId = 1, CourseId = 5, UserId = 100, FollowedAt = DateTime.UtcNow, UnfollowedAt = null },
                new CourseFollower { CourseFollowerId = 2, CourseId = 5, UserId = 200, FollowedAt = DateTime.UtcNow, UnfollowedAt = null },
                new CourseFollower { CourseFollowerId = 3, CourseId = 5, UserId = 300, FollowedAt = DateTime.UtcNow, UnfollowedAt = DateTime.UtcNow } // unfollowed
            }
        };

        _repoMock.Setup(r => r.GetByIdWithDetailsAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        var result = await handler.Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(5, result.CourseId);
        Assert.Equal("PRN211", result.CourseCode);
        Assert.True(result.IsFollowing);
        Assert.Equal(2, result.FollowersCount); // 2 active followers
        Assert.Single(result.Tags);
        Assert.Equal("dotnet", result.Tags[0]);
        Assert.Single(result.Curricula);
        Assert.Equal("SE_2024", result.Curricula[0].CurriculumCode);
        Assert.Equal("SE", result.Curricula[0].MajorCode);
        Assert.Equal(5, result.Curricula[0].SemesterNumber);
        Assert.True(result.Curricula[0].IsRequired);
    }

    [Fact]
    public async Task GetCourseByIdQuery_CourseNotFound_ThrowsNotFoundException()
    {
        var handler = new GetCourseByIdQueryHandler(_repoMock.Object);
        var query = new GetCourseByIdQuery(CourseId: 999);

        _repoMock.Setup(r => r.GetByIdWithDetailsAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseNode?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(query, CancellationToken.None));
    }

    [Fact]
    public async Task GetCourseByIdQuery_InvalidId_ThrowsValidationException()
    {
        var handler = new GetCourseByIdQueryHandler(_repoMock.Object);
        var query = new GetCourseByIdQuery(CourseId: 0);

        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(query, CancellationToken.None));
    }
}
