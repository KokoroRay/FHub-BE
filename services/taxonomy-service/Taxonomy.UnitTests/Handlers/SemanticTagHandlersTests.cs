using FluentAssertions;
using Moq;
using Taxonomy.Application.DTOs.SemanticTags;
using Taxonomy.Application.Features.SemanticTags.Commands.CreateSemanticTag;
using Taxonomy.Application.Features.SemanticTags.Queries.GetSemanticTagById;
using Taxonomy.Application.Features.SemanticTags.Queries.GetSemanticTags;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Xunit;

namespace Taxonomy.UnitTests.Handlers;

public class SemanticTagHandlersTests
{
    private readonly Mock<ISemanticTagRepository> _repoMock;

    public SemanticTagHandlersTests()
    {
        _repoMock = new Mock<ISemanticTagRepository>();
    }

    [Fact]
    public async Task CreateSemanticTag_ValidCommand_ShouldCreateAndReturnDto()
    {
        // Arrange
        var command = new CreateSemanticTagCommand(
            TagName: "Microservices Architecture",
            Description: "Patterns and designs for microservices",
            IsAiGenerated: false,
            Status: "ACTIVE",
            CreatedByUserId: 100
        );

        _repoMock.Setup(r => r.ExistsNormalizedNameAsync("microservices-architecture", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _repoMock.Setup(r => r.AddAsync(It.IsAny<SemanticTag>(), It.IsAny<CancellationToken>()))
            .Callback<SemanticTag, CancellationToken>((t, _) =>
            {
                t.SemanticTagId = 1;
            })
            .ReturnsAsync((SemanticTag t, CancellationToken _) => t);

        _repoMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new CreateSemanticTagCommandHandler(_repoMock.Object);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.SemanticTagId.Should().Be(1);
        result.TagName.Should().Be("Microservices Architecture");
        result.NormalizedName.Should().Be("microservices-architecture");
        result.Description.Should().Be("Patterns and designs for microservices");
        result.Status.Should().Be("ACTIVE");
        result.UsageCount.Should().Be(0);

        _repoMock.Verify(r => r.AddAsync(It.IsAny<SemanticTag>(), It.IsAny<CancellationToken>()), Times.Once);
        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateSemanticTag_DuplicateNormalizedName_ShouldThrowConflictException()
    {
        // Arrange
        var command = new CreateSemanticTagCommand(
            TagName: "Microservices Architecture",
            Description: null,
            IsAiGenerated: false,
            Status: "ACTIVE",
            CreatedByUserId: 100
        );

        _repoMock.Setup(r => r.ExistsNormalizedNameAsync("microservices-architecture", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new CreateSemanticTagCommandHandler(_repoMock.Object);

        // Act
        Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*microservices-architecture*");

        _repoMock.Verify(r => r.AddAsync(It.IsAny<SemanticTag>(), It.IsAny<CancellationToken>()), Times.Never);
        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateSemanticTag_EmptyTagName_ShouldThrowValidationException(string emptyName)
    {
        // Arrange
        var command = new CreateSemanticTagCommand(
            TagName: emptyName,
            Description: null,
            IsAiGenerated: false,
            Status: "ACTIVE",
            CreatedByUserId: null
        );

        var handler = new CreateSemanticTagCommandHandler(_repoMock.Object);

        // Act
        Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task GetSemanticTags_ShouldReturnPagedResultWithUsageCounts()
    {
        // Arrange
        var query = new GetSemanticTagsQuery(
            Search: "data",
            Status: "ACTIVE",
            IsAiGenerated: null,
            SortBy: "name",
            SortDir: "asc",
            PageNumber: 1,
            PageSize: 10
        );

        var tags = new List<SemanticTag>
        {
            new() { SemanticTagId = 1, TagName = "Data Structures", NormalizedName = "data-structures", Status = "ACTIVE" },
            new() { SemanticTagId = 2, TagName = "Database Design", NormalizedName = "database-design", Status = "ACTIVE" }
        };

        var usageCounts = new Dictionary<long, int>
        {
            { 1, 15 },
            { 2, 7 }
        };

        _repoMock.Setup(r => r.GetPagedAsync("data", "ACTIVE", null, "name", "asc", 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((tags, 2, usageCounts));

        var handler = new GetSemanticTagsQueryHandler(_repoMock.Object);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.TotalCount.Should().Be(2);
        result.Items.Should().HaveCount(2);
        result.Items[0].SemanticTagId.Should().Be(1);
        result.Items[0].UsageCount.Should().Be(15);
        result.Items[1].SemanticTagId.Should().Be(2);
        result.Items[1].UsageCount.Should().Be(7);
    }

    [Fact]
    public async Task GetSemanticTagById_ExistingId_ShouldReturnDetailDto()
    {
        // Arrange
        var tag = new SemanticTag
        {
            SemanticTagId = 5,
            TagName = "C#",
            NormalizedName = "c-sharp",
            Description = "Modern OOP programming language",
            Status = "ACTIVE"
        };

        _repoMock.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        _repoMock.Setup(r => r.GetUsageCountsAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TotalUsage: 25, CourseNodeUsage: 10, ContentUsage: 15));

        var handler = new GetSemanticTagByIdQueryHandler(_repoMock.Object);

        // Act
        var result = await handler.Handle(new GetSemanticTagByIdQuery(5), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.SemanticTagId.Should().Be(5);
        result.TagName.Should().Be("C#");
        result.NormalizedName.Should().Be("c-sharp");
        result.UsageCount.Should().Be(25);
        result.CourseNodeUsageCount.Should().Be(10);
        result.ContentUsageCount.Should().Be(15);
    }

    [Fact]
    public async Task GetSemanticTagById_NotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        _repoMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SemanticTag?)null);

        var handler = new GetSemanticTagByIdQueryHandler(_repoMock.Object);

        // Act
        Func<Task> act = async () => await handler.Handle(new GetSemanticTagByIdQuery(999), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}
