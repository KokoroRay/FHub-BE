using FluentAssertions;
using Moq;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.Features.Majors.Queries.GetMajorsList;
using Taxonomy.Domain.Entities;
using Taxonomy.Application.Interfaces;
using Xunit;

namespace Taxonomy.Tests.Handlers;

public class GetMajorsListQueryHandlerTests
{
    private readonly Mock<IMajorRepository> _majorRepoMock;
    private readonly GetMajorsListQueryHandler _handler;

    public GetMajorsListQueryHandlerTests()
    {
        _majorRepoMock = new Mock<IMajorRepository>();
        _handler = new GetMajorsListQueryHandler(_majorRepoMock.Object);
    }

    [Fact]
    public async Task Handle_ValidQuery_ShouldReturnPagedResult()
    {
        // Arrange
        var majors = new List<Major>
        {
            new()
            {
                MajorId = 1,
                MajorCode = "SE",
                MajorName = "Software Engineering",
                Description = "SE Major",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new()
            {
                MajorId = 2,
                MajorCode = "IA",
                MajorName = "Information Assurance",
                Description = "IA Major",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        _majorRepoMock.Setup(x => x.GetPagedListAsync(1, 10, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((majors, 2));

        var query = new GetMajorsListQuery(1, 10, null, null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().HaveCount(2);
        result.TotalCount.Should().Be(2);
        result.PageNumber.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.TotalPages.Should().Be(1);
        result.HasNextPage.Should().BeFalse();
        result.HasPreviousPage.Should().BeFalse();
        result.Items[0].MajorCode.Should().Be("SE");
        result.Items[1].MajorCode.Should().Be("IA");
    }

    [Fact]
    public async Task Handle_WithSearchTermAndActiveFilter_ShouldPassArgumentsToRepository()
    {
        // Arrange
        var majors = new List<Major>
        {
            new()
            {
                MajorId = 1,
                MajorCode = "SE",
                MajorName = "Software Engineering",
                Description = "SE Major",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        _majorRepoMock.Setup(x => x.GetPagedListAsync(2, 5, "Software", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync((majors, 6));

        var query = new GetMajorsListQuery(2, 5, "Software", true);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().HaveCount(1);
        result.TotalCount.Should().Be(6);
        result.PageNumber.Should().Be(2);
        result.PageSize.Should().Be(5);
        result.TotalPages.Should().Be(2);
        result.HasNextPage.Should().BeFalse();
        result.HasPreviousPage.Should().BeTrue();

        _majorRepoMock.Verify(x => x.GetPagedListAsync(2, 5, "Software", true, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NoMatchingMajors_ShouldReturnEmptyPagedResult()
    {
        // Arrange
        _majorRepoMock.Setup(x => x.GetPagedListAsync(1, 10, "NonExistent", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Major>(), 0));

        var query = new GetMajorsListQuery(1, 10, "NonExistent", null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
        result.TotalPages.Should().Be(0);
    }
}
