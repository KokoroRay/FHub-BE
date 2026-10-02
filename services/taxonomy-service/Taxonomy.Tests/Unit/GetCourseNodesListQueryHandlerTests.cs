using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Taxonomy.Application.Features.Queries.CourseNodes;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Tests.Helpers;
using Xunit;

namespace Taxonomy.Tests.Unit;

public sealed class GetCourseNodesListQueryHandlerTests
{
    private readonly Mock<ICourseNodeRepository> _repositoryMock;
    private readonly GetCourseNodesListQueryHandler _handler;

    public GetCourseNodesListQueryHandlerTests()
    {
        _repositoryMock = new Mock<ICourseNodeRepository>();
        var mapper = MapperHelper.Create();
        var logger = Mock.Of<ILogger<GetCourseNodesListQueryHandler>>();
        _handler = new GetCourseNodesListQueryHandler(_repositoryMock.Object, mapper, logger);
    }

    private static List<CourseNode> SampleNodes() =>
    [
        new CourseNode { CourseNodeId = 1, CourseCode = "PRN231", CourseName = "Web API", IsActive = true },
        new CourseNode { CourseNodeId = 2, CourseCode = "SWP391", CourseName = "Software Project", IsActive = true },
        new CourseNode { CourseNodeId = 3, CourseCode = "MAT101", CourseName = "Mathematics", IsActive = false }
    ];

    [Fact]
    public async Task Handle_NoFilters_ReturnsPagedResult()
    {
        // Arrange
        var nodes = SampleNodes();
        _repositoryMock
            .Setup(r => r.GetPagedAsync(null, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<CourseNode>)nodes.AsReadOnly(), 3));

        // Act
        var result = await _handler.Handle(new GetCourseNodesListQuery(null, null, 1, 20), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.TotalCount.Should().Be(3);
        result.Items.Should().HaveCount(3);
        result.PageNumber.Should().Be(1);
        result.PageSize.Should().Be(20);
        result.TotalPages.Should().Be(1);
        result.HasNextPage.Should().BeFalse();
        result.HasPreviousPage.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_PageSizeExceedsMax_ClampedTo100()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetPagedAsync(null, null, 1, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<CourseNode>)new List<CourseNode>().AsReadOnly(), 0));

        // Act
        var result = await _handler.Handle(
            new GetCourseNodesListQuery(null, null, 1, 999), // 999 exceeds max
            CancellationToken.None);

        // Assert
        result.PageSize.Should().Be(100);
        _repositoryMock.Verify(r =>
            r.GetPagedAsync(null, null, 1, 100, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WithSearchTerm_PassesSearchTermToRepository()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetPagedAsync("PRN", null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<CourseNode>)new[] {
                new CourseNode { CourseNodeId = 1, CourseCode = "PRN231", CourseName = "Web API", IsActive = true }
            }.ToList().AsReadOnly(), 1));

        // Act
        var result = await _handler.Handle(
            new GetCourseNodesListQuery("PRN", null, 1, 20), CancellationToken.None);

        // Assert
        result.TotalCount.Should().Be(1);
        result.Items.First().CourseCode.Should().Be("PRN231");
    }

    [Fact]
    public async Task Handle_FilterActiveOnly_PassesIsActiveTrueToRepository()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetPagedAsync(null, true, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<CourseNode>)SampleNodes()
                .Where(n => n.IsActive).ToList().AsReadOnly(), 2));

        // Act
        var result = await _handler.Handle(
            new GetCourseNodesListQuery(null, true, 1, 20), CancellationToken.None);

        // Assert
        result.TotalCount.Should().Be(2);
        result.Items.Should().AllSatisfy(n => n.IsActive.Should().BeTrue());
    }

    [Fact]
    public async Task Handle_SecondPage_ReturnsCorrectPaginationMetadata()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetPagedAsync(null, null, 2, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<CourseNode>)new List<CourseNode>().AsReadOnly(), 25));

        // Act
        var result = await _handler.Handle(
            new GetCourseNodesListQuery(null, null, 2, 10), CancellationToken.None);

        // Assert
        result.TotalPages.Should().Be(3);
        result.HasPreviousPage.Should().BeTrue();
        result.HasNextPage.Should().BeTrue();
    }
}
