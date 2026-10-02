using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Taxonomy.Application.DTOs.CourseNodes;
using Taxonomy.Application.Features.Commands.CourseNodes;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Tests.Helpers;
using Xunit;

namespace Taxonomy.Tests.Unit;

/// <summary>
/// Unit tests for <see cref="CreateCourseNodeCommandHandler"/>.
/// All dependencies are mocked using Moq.
/// </summary>
public sealed class CreateCourseNodeCommandHandlerTests
{
    private readonly Mock<ICourseNodeRepository> _repositoryMock;
    private readonly CreateCourseNodeCommandHandler _handler;

    public CreateCourseNodeCommandHandlerTests()
    {
        _repositoryMock = new Mock<ICourseNodeRepository>();
        var mapper = MapperHelper.Create();
        var logger = Mock.Of<ILogger<CreateCourseNodeCommandHandler>>();
        _handler = new CreateCourseNodeCommandHandler(_repositoryMock.Object, mapper, logger);
    }

    [Fact]
    public async Task Handle_ValidCommand_ReturnsCreatedCourseNodeDto()
    {
        // Arrange
        var command = new CreateCourseNodeCommand("PRN231", "Web API with .NET", "Learn REST APIs", 3, true);

        _repositoryMock
            .Setup(r => r.ExistsByCourseCodeAsync("PRN231", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseNode cn, CancellationToken _) =>
            {
                cn.CourseNodeId = 1;
                return cn;
            });

        _repositoryMock
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.CourseNodeId.Should().Be(1);
        result.CourseCode.Should().Be("PRN231");
        result.CourseName.Should().Be("Web API with .NET");
        result.CreditCount.Should().Be(3);
        result.IsActive.Should().BeTrue();

        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_DuplicateCourseCode_ThrowsCourseCodeAlreadyExistsException()
    {
        // Arrange
        var command = new CreateCourseNodeCommand("PRN231", "Duplicate Course", null, null, true);

        _repositoryMock
            .Setup(r => r.ExistsByCourseCodeAsync("PRN231", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act & Assert
        await _handler
            .Invoking(h => h.Handle(command, CancellationToken.None))
            .Should()
            .ThrowAsync<CourseCodeAlreadyExistsException>()
            .WithMessage("*PRN231*");

        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_CourseCodeIsNormalisedToUpperCase()
    {
        // Arrange
        var command = new CreateCourseNodeCommand("prn231", "Lower Case Code", null, null, true);

        _repositoryMock
            .Setup(r => r.ExistsByCourseCodeAsync("PRN231", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        CourseNode? captured = null;
        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()))
            .Callback<CourseNode, CancellationToken>((cn, _) => captured = cn)
            .ReturnsAsync((CourseNode cn, CancellationToken _) => { cn.CourseNodeId = 2; return cn; });

        _repositoryMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert — stored entity has normalised code
        captured.Should().NotBeNull();
        captured!.CourseCode.Should().Be("PRN231");
    }

    [Fact]
    public async Task Handle_NullDescription_SetsDescriptionToNull()
    {
        // Arrange
        var command = new CreateCourseNodeCommand("MAT101", "Mathematics", null, null, true);

        _repositoryMock
            .Setup(r => r.ExistsByCourseCodeAsync("MAT101", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseNode cn, CancellationToken _) => { cn.CourseNodeId = 3; return cn; });

        _repositoryMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Description.Should().BeNull();
    }

    [Fact]
    public async Task Handle_IsActiveDefaultsToTrue_WhenNotSpecified()
    {
        // Arrange
        var command = new CreateCourseNodeCommand("PHY101", "Physics", null, 4);

        _repositoryMock
            .Setup(r => r.ExistsByCourseCodeAsync("PHY101", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<CourseNode>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseNode cn, CancellationToken _) => { cn.CourseNodeId = 4; return cn; });

        _repositoryMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsActive.Should().BeTrue();
    }
}
