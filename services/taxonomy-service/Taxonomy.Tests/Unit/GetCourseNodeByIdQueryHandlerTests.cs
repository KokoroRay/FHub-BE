using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Taxonomy.Application.Features.Queries.CourseNodes;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Tests.Helpers;
using Xunit;

namespace Taxonomy.Tests.Unit;

public sealed class GetCourseNodeByIdQueryHandlerTests
{
    private readonly Mock<ICourseNodeRepository> _repositoryMock;
    private readonly GetCourseNodeByIdQueryHandler _handler;

    public GetCourseNodeByIdQueryHandlerTests()
    {
        _repositoryMock = new Mock<ICourseNodeRepository>();
        var mapper = MapperHelper.Create();
        var logger = Mock.Of<ILogger<GetCourseNodeByIdQueryHandler>>();
        _handler = new GetCourseNodeByIdQueryHandler(_repositoryMock.Object, mapper, logger);
    }

    [Fact]
    public async Task Handle_ExistingNode_ReturnsCourseNodeDetailDto()
    {
        // Arrange
        var node = new CourseNode
        {
            CourseNodeId = 1,
            CourseCode = "PRN231",
            CourseName = "Web API with .NET",
            Description = "REST, gRPC, SignalR",
            CreditCount = 3,
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddDays(-30),
            UpdatedAt = DateTime.UtcNow.AddDays(-1),
            CourseNodeTags = new List<CourseNodeTag> { new() },
            CurriculumCourses = new List<CurriculumCourse> { new(), new() },
            CourseNodeFollowers = new List<CourseNodeFollower>()
        };

        _repositoryMock
            .Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(node);

        // Act
        var result = await _handler.Handle(new GetCourseNodeByIdQuery(1), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.CourseNodeId.Should().Be(1);
        result.CourseCode.Should().Be("PRN231");
        result.TagCount.Should().Be(1);
        result.CurriculumCount.Should().Be(2);
        result.FollowerCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_NodeNotFound_ThrowsCourseNodeNotFoundException()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetByIdWithDetailsAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseNode?)null);

        // Act & Assert
        await _handler
            .Invoking(h => h.Handle(new GetCourseNodeByIdQuery(999), CancellationToken.None))
            .Should()
            .ThrowAsync<CourseNodeNotFoundException>()
            .WithMessage("*999*");
    }
}
