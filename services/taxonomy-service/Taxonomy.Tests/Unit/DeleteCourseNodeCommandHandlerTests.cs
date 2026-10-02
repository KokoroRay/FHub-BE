using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Taxonomy.Application.Features.Commands.CourseNodes;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Xunit;

namespace Taxonomy.Tests.Unit;

public sealed class DeleteCourseNodeCommandHandlerTests
{
    private readonly Mock<ICourseNodeRepository> _repositoryMock;
    private readonly DeleteCourseNodeCommandHandler _handler;

    public DeleteCourseNodeCommandHandlerTests()
    {
        _repositoryMock = new Mock<ICourseNodeRepository>();
        var logger = Mock.Of<ILogger<DeleteCourseNodeCommandHandler>>();
        _handler = new DeleteCourseNodeCommandHandler(_repositoryMock.Object, logger);
    }

    [Fact]
    public async Task Handle_ActiveNode_SetsIsActiveFalse()
    {
        // Arrange
        var node = new CourseNode
        {
            CourseNodeId = 1,
            CourseCode = "PRN231",
            CourseName = "Web API",
            IsActive = true
        };

        _repositoryMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(node);

        CourseNode? captured = null;
        _repositoryMock
            .Setup(r => r.UpdateAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()))
            .Callback<CourseNode, CancellationToken>((cn, _) => captured = cn)
            .Returns(Task.CompletedTask);

        _repositoryMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        // Act
        await _handler.Handle(new DeleteCourseNodeCommand(1), CancellationToken.None);

        // Assert — soft delete applied
        captured.Should().NotBeNull();
        captured!.IsActive.Should().BeFalse();

        _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NodeNotFound_ThrowsCourseNodeNotFoundException()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetByIdAsync(404, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseNode?)null);

        // Act & Assert
        await _handler
            .Invoking(h => h.Handle(new DeleteCourseNodeCommand(404), CancellationToken.None))
            .Should()
            .ThrowAsync<CourseNodeNotFoundException>()
            .WithMessage("*404*");

        _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_AlreadyInactiveNode_ThrowsCourseNodeAlreadyInactiveException()
    {
        // Arrange
        var node = new CourseNode
        {
            CourseNodeId = 2,
            CourseCode = "SWP391",
            CourseName = "Software Project",
            IsActive = false // already deactivated
        };

        _repositoryMock
            .Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(node);

        // Act & Assert
        await _handler
            .Invoking(h => h.Handle(new DeleteCourseNodeCommand(2), CancellationToken.None))
            .Should()
            .ThrowAsync<CourseNodeAlreadyInactiveException>()
            .WithMessage("*2*");

        _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
