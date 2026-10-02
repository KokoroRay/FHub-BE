using FluentAssertions;
using Moq;
using Taxonomy.Application.Features.Majors.Queries.GetMajorById;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;
using Xunit;

namespace Taxonomy.UnitTests.Handlers;

public class GetMajorByIdQueryHandlerTests
{
    private readonly Mock<IMajorRepository> _majorRepoMock;
    private readonly GetMajorByIdQueryHandler _handler;

    public GetMajorByIdQueryHandlerTests()
    {
        _majorRepoMock = new Mock<IMajorRepository>();
        _handler = new GetMajorByIdQueryHandler(_majorRepoMock.Object);
    }

    [Fact]
    public async Task Handle_ExistingMajor_ShouldReturnDto()
    {
        // Arrange
        var major = new Major
        {
            MajorId = 1,
            MajorCode = "SE",
            MajorName = "Software Engineering",
            Description = "Test desc",
            IsActive = true
        };

        _majorRepoMock.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(major);

        // Act
        var result = await _handler.Handle(new GetMajorByIdQuery(1), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.MajorId.Should().Be(1);
        result.MajorCode.Should().Be("SE");
        result.MajorName.Should().Be("Software Engineering");
    }

    [Fact]
    public async Task Handle_NonExistingMajor_ShouldThrowNotFoundException()
    {
        // Arrange
        _majorRepoMock.Setup(x => x.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Major?)null);

        // Act
        Func<Task> act = async () => await _handler.Handle(new GetMajorByIdQuery(999), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*999*");
    }
}
