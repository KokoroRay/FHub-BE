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
        _repoMock.Setup(r => r.GetPagedAsync(null, true, 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((mockList, 1));

        var result = await handler.Handle(query, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Single(result.Items);
        Assert.Equal(1, result.TotalCount);
        Assert.Equal("SSL101", result.Items[0].CourseCode);
    }
}
