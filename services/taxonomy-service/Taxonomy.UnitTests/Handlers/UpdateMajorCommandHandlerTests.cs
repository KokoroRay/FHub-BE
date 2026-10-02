using FluentAssertions;
using Moq;
using Taxonomy.Application.Features.Majors.Commands.UpdateMajor;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;
using Xunit;

namespace Taxonomy.UnitTests.Handlers;

public class UpdateMajorCommandHandlerTests
{
    private readonly Mock<IMajorRepository> _majorRepoMock;
    private readonly UpdateMajorCommandHandler _handler;

    public UpdateMajorCommandHandlerTests()
    {
        _majorRepoMock = new Mock<IMajorRepository>();
        _handler = new UpdateMajorCommandHandler(_majorRepoMock.Object);
    }

    [Fact]
    public async Task Handle_ValidCommand_ShouldUpdateMajorAndReturnDto()
    {
        // Arrange
        var existingMajor = new Major
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Engineering",
            Description = "Old desc",
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddDays(-10),
            UpdatedAt = DateTime.UtcNow.AddDays(-10)
        };

        var command = new UpdateMajorCommand
        {
            MajorId = 1,
            MajorCode = "SE-ADV",
            MajorName = "Software Engineering Advanced",
            Description = "Updated desc",
            IsActive = true
        };

        _majorRepoMock.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingMajor);

        _majorRepoMock.Setup(x => x.ExistsCodeAsync("SE-ADV", 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _majorRepoMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.MajorId.Should().Be(1);
        result.MajorCode.Should().Be("SE-ADV");
        result.MajorName.Should().Be("Software Engineering Advanced");
        result.Description.Should().Be("Updated desc");

        _majorRepoMock.Verify(x => x.Update(It.IsAny<Major>()), Times.Once);
        _majorRepoMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NonExistingMajor_ShouldThrowNotFoundException()
    {
        // Arrange
        var command = new UpdateMajorCommand
        {
            MajorId = 999,
            MajorCode = "SE",
            MajorName = "Software Engineering"
        };

        _majorRepoMock.Setup(x => x.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Major?)null);

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*999*");
    }

    [Fact]
    public async Task Handle_DuplicateCodeOnOtherMajor_ShouldThrowConflictException()
    {
        // Arrange
        var existingMajor = new Major
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Engineering"
        };

        var command = new UpdateMajorCommand
        {
            MajorId = 1,
            MajorCode = "IA",
            MajorName = "Information Assurance"
        };

        _majorRepoMock.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingMajor);

        _majorRepoMock.Setup(x => x.ExistsCodeAsync("IA", 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*IA*");
    }
}
