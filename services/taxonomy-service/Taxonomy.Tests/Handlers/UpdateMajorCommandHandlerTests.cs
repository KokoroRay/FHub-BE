using FluentAssertions;
using Moq;
using Taxonomy.Application.Features.Majors.Commands.UpdateMajor;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;
using Xunit;

namespace Taxonomy.Tests.Handlers;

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
    public async Task Handle_ExistingMajor_ShouldUpdateAndReturnDto()
    {
        // Arrange
        var major = new Major
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Eng",
            Description = "Old Desc",
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };

        var command = new UpdateMajorCommand(
            MajorId: 1,
            MajorName: "Software Engineering Updated",
            Description: "New Description",
            IsActive: false
        );

        _majorRepoMock.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(major);

        _majorRepoMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.MajorId.Should().Be(1);
        result.MajorCode.Should().Be("SE");
        result.MajorName.Should().Be("Software Engineering Updated");
        result.Description.Should().Be("New Description");
        result.IsActive.Should().BeFalse();

        _majorRepoMock.Verify(x => x.Update(major), Times.Once);
        _majorRepoMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NonExistentMajor_ShouldThrowNotFoundException()
    {
        // Arrange
        var command = new UpdateMajorCommand(
            MajorId: 999,
            MajorName: "Non-existent Major"
        );

        _majorRepoMock.Setup(x => x.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Major?)null);

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*999*");

        _majorRepoMock.Verify(x => x.Update(It.IsAny<Major>()), Times.Never);
        _majorRepoMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
