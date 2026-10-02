using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Taxonomy.Application.Features.Commands.CourseNodes;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Tests.Helpers;
using Xunit;

namespace Taxonomy.Tests.Unit;

public sealed class UpdateCourseNodeCommandHandlerTests
{
    private readonly Mock<ICourseNodeRepository> _repositoryMock;
    private readonly UpdateCourseNodeCommandHandler _handler;

    public UpdateCourseNodeCommandHandlerTests()
    {
        _repositoryMock = new Mock<ICourseNodeRepository>();
        var mapper = MapperHelper.Create();
        var logger = Mock.Of<ILogger<UpdateCourseNodeCommandHandler>>();
        _handler = new UpdateCourseNodeCommandHandler(_repositoryMock.Object, mapper, logger);
    }

    private static CourseNode SampleNode(long id = 1) => new()
    {
        CourseNodeId = id,
        CourseCode = "PRN231",
        CourseName = "Web API",
        Description = "Old description",
        CreditCount = 3,
        IsActive = true,
        CreatedAt = DateTime.UtcNow.AddDays(-1),
        UpdatedAt = DateTime.UtcNow.AddDays(-1)
    };

    [Fact]
    public async Task Handle_ExistingNode_UpdatesMetadata()
    {
        // Arrange
        var node = SampleNode();
        var command = new UpdateCourseNodeCommand(1, "Updated Name", "New description", 4, true);

        _repositoryMock
            .SetupSequence(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(node)   // First call in handler for update
            .ReturnsAsync(new CourseNode // Second call to re-fetch after update
            {
                CourseNodeId = 1,
                CourseCode = "PRN231",
                CourseName = "Updated Name",
                Description = "New description",
                CreditCount = 4,
                IsActive = true
            });

        _repositoryMock.Setup(r => r.UpdateAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _repositoryMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.CourseName.Should().Be("Updated Name");
        result.Description.Should().Be("New description");
        result.CreditCount.Should().Be(4);
        // CourseCode must not be changed
        result.CourseCode.Should().Be("PRN231");

        _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NodeNotFound_ThrowsCourseNodeNotFoundException()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseNode?)null);

        var command = new UpdateCourseNodeCommand(999, "Name", null, null, true);

        // Act & Assert
        await _handler
            .Invoking(h => h.Handle(command, CancellationToken.None))
            .Should()
            .ThrowAsync<CourseNodeNotFoundException>()
            .WithMessage("*999*");
    }

    [Fact]
    public async Task Handle_CanDeactivateActiveNode()
    {
        // Arrange
        var node = SampleNode();
        var command = new UpdateCourseNodeCommand(1, "Web API", null, null, false);

        _repositoryMock
            .SetupSequence(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(node)
            .ReturnsAsync(new CourseNode { CourseNodeId = 1, CourseCode = "PRN231", CourseName = "Web API", IsActive = false });

        _repositoryMock.Setup(r => r.UpdateAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _repositoryMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_TrimsWhitespaceFromCourseName()
    {
        // Arrange
        var node = SampleNode();
        var command = new UpdateCourseNodeCommand(1, "  Trimmed Name  ", null, null, true);

        CourseNode? captured = null;
        _repositoryMock
            .SetupSequence(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(node)
            .ReturnsAsync(node);

        _repositoryMock
            .Setup(r => r.UpdateAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()))
            .Callback<CourseNode, CancellationToken>((cn, _) => captured = cn)
            .Returns(Task.CompletedTask);

        _repositoryMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        captured!.CourseName.Should().Be("Trimmed Name");
    }
}
