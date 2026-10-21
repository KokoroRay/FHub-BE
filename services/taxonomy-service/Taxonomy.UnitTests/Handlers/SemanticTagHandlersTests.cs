using FluentAssertions;
using Moq;
using Taxonomy.Application.DTOs.SemanticTags;
using Taxonomy.Application.Features.SemanticTags.Commands.CreateSemanticTag;
using Taxonomy.Application.Features.SemanticTags.Commands.MergeSemanticTags;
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

    [Fact]
    public async Task UpdateSemanticTag_ValidCommand_ShouldUpdateAndReturnDto()
    {
        // Arrange
        var existingTag = new SemanticTag
        {
            SemanticTagId = 1,
            TagName = "Old Name",
            NormalizedName = "old-name",
            Description = "Old Description",
            Status = "ACTIVE",
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };

        var command = new Taxonomy.Application.Features.SemanticTags.Commands.UpdateSemanticTag.UpdateSemanticTagCommand(
            SemanticTagId: 1,
            TagName: "New Tag Name",
            Description: "Updated Description",
            Status: "ACTIVE",
            UpdatedByUserId: 100
        );

        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingTag);

        _repoMock.Setup(r => r.ExistsNormalizedNameAsync("new-tag-name", 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _repoMock.Setup(r => r.GetUsageCountsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TotalUsage: 5, CourseNodeUsage: 2, ContentUsage: 3));

        var handler = new Taxonomy.Application.Features.SemanticTags.Commands.UpdateSemanticTag.UpdateSemanticTagCommandHandler(_repoMock.Object);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.SemanticTagId.Should().Be(1);
        result.TagName.Should().Be("New Tag Name");
        result.NormalizedName.Should().Be("new-tag-name");
        result.Description.Should().Be("Updated Description");
        result.UsageCount.Should().Be(5);

        _repoMock.Verify(r => r.UpdateAsync(existingTag, It.IsAny<CancellationToken>()), Times.Once);
        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateSemanticTag_NotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        var command = new Taxonomy.Application.Features.SemanticTags.Commands.UpdateSemanticTag.UpdateSemanticTagCommand(
            SemanticTagId: 999,
            TagName: "Some Tag",
            Description: null,
            Status: "ACTIVE",
            UpdatedByUserId: null
        );

        _repoMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SemanticTag?)null);

        var handler = new Taxonomy.Application.Features.SemanticTags.Commands.UpdateSemanticTag.UpdateSemanticTagCommandHandler(_repoMock.Object);

        // Act
        Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task UpdateSemanticTag_DuplicateNormalizedName_ShouldThrowConflictException()
    {
        // Arrange
        var existingTag = new SemanticTag
        {
            SemanticTagId = 1,
            TagName = "Original",
            NormalizedName = "original"
        };

        var command = new Taxonomy.Application.Features.SemanticTags.Commands.UpdateSemanticTag.UpdateSemanticTagCommand(
            SemanticTagId: 1,
            TagName: "Already Taken",
            Description: null,
            Status: "ACTIVE",
            UpdatedByUserId: null
        );

        _repoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingTag);

        _repoMock.Setup(r => r.ExistsNormalizedNameAsync("already-taken", 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new Taxonomy.Application.Features.SemanticTags.Commands.UpdateSemanticTag.UpdateSemanticTagCommandHandler(_repoMock.Object);

        // Act
        Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*already-taken*");
    }

    [Fact]
    public async Task DeleteSemanticTag_ValidId_ShouldDeactivateTag()
    {
        // Arrange
        var tag = new SemanticTag
        {
            SemanticTagId = 3,
            TagName = "Unused Tag",
            Status = "ACTIVE"
        };

        _repoMock.Setup(r => r.GetByIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        var handler = new Taxonomy.Application.Features.SemanticTags.Commands.DeleteSemanticTag.DeleteSemanticTagCommandHandler(_repoMock.Object);

        // Act
        var result = await handler.Handle(
            new Taxonomy.Application.Features.SemanticTags.Commands.DeleteSemanticTag.DeleteSemanticTagCommand(3, 1),
            CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        tag.Status.Should().Be("INACTIVE");

        _repoMock.Verify(r => r.UpdateAsync(tag, It.IsAny<CancellationToken>()), Times.Once);
        _repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteSemanticTag_AlreadyInactive_ShouldReturnIdempotentMessage()
    {
        // Arrange
        var tag = new SemanticTag
        {
            SemanticTagId = 3,
            TagName = "Already Inactive Tag",
            Status = "INACTIVE"
        };

        _repoMock.Setup(r => r.GetByIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        var handler = new Taxonomy.Application.Features.SemanticTags.Commands.DeleteSemanticTag.DeleteSemanticTagCommandHandler(_repoMock.Object);

        // Act
        var result = await handler.Handle(
            new Taxonomy.Application.Features.SemanticTags.Commands.DeleteSemanticTag.DeleteSemanticTagCommand(3, 1),
            CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        result.Message.Should().Contain("trước đó");
        _repoMock.Verify(r => r.UpdateAsync(It.IsAny<SemanticTag>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteSemanticTag_NotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        _repoMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SemanticTag?)null);

        var handler = new Taxonomy.Application.Features.SemanticTags.Commands.DeleteSemanticTag.DeleteSemanticTagCommandHandler(_repoMock.Object);

        // Act
        Func<Task> act = async () => await handler.Handle(
            new Taxonomy.Application.Features.SemanticTags.Commands.DeleteSemanticTag.DeleteSemanticTagCommand(999, 1),
            CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    // -------------------------------------------------------------------------
    // Phase 3: Merge Semantic Tags Tests (WBS 18.4 / UC31.4 / BR-56)
    // -------------------------------------------------------------------------

    [Fact]
    public async Task MergeSemanticTags_ValidCommand_ShouldMergeAndReturnResult()
    {
        // Arrange
        var command = new MergeSemanticTagsCommand(
            DestinationTagId: 10,
            SourceTagIds: new List<long> { 11, 12 },
            PerformedByUserId: 1
        );

        var expectedResult = new MergeSemanticTagsResultDto
        {
            DestinationTagId = 10,
            DestinationTagName = "Clean Architecture",
            MergedSourceTagIds = new List<long> { 11, 12 }.AsReadOnly(),
            AffectedCourseNodeTags = 3,
            AffectedContentTags = 2,
            AffectedMutedTags = 1,
            Message = "Gộp thành công 2 thẻ nguồn vào thẻ 'Clean Architecture'."
        };

        _repoMock.Setup(r => r.MergeTagsAsync(10, It.IsAny<IReadOnlyList<long>>(), 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        var handler = new MergeSemanticTagsCommandHandler(_repoMock.Object);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.DestinationTagId.Should().Be(10);
        result.DestinationTagName.Should().Be("Clean Architecture");
        result.MergedSourceTagIds.Should().HaveCount(2);
        result.AffectedCourseNodeTags.Should().Be(3);
        result.AffectedContentTags.Should().Be(2);
        result.AffectedMutedTags.Should().Be(1);

        _repoMock.Verify(r => r.MergeTagsAsync(10, command.SourceTagIds, 1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MergeSemanticTags_DestinationInSourceTags_ShouldThrowValidationException()
    {
        // Arrange
        var command = new MergeSemanticTagsCommand(
            DestinationTagId: 10,
            SourceTagIds: new List<long> { 10, 11 },
            PerformedByUserId: 1
        );

        var handler = new MergeSemanticTagsCommandHandler(_repoMock.Object);

        // Act
        Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().ContainKey("SourceTagIds");
        _repoMock.Verify(r => r.MergeTagsAsync(It.IsAny<long>(), It.IsAny<IReadOnlyList<long>>(), It.IsAny<long?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MergeSemanticTags_EmptySourceTags_ShouldThrowValidationException()
    {
        // Arrange
        var command = new MergeSemanticTagsCommand(
            DestinationTagId: 10,
            SourceTagIds: new List<long>(),
            PerformedByUserId: 1
        );

        var handler = new MergeSemanticTagsCommandHandler(_repoMock.Object);

        // Act
        Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().ContainKey("SourceTagIds");
        _repoMock.Verify(r => r.MergeTagsAsync(It.IsAny<long>(), It.IsAny<IReadOnlyList<long>>(), It.IsAny<long?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MergeSemanticTags_InvalidDestinationId_ShouldThrowValidationException()
    {
        // Arrange
        var command = new MergeSemanticTagsCommand(
            DestinationTagId: 0,
            SourceTagIds: new List<long> { 11 },
            PerformedByUserId: 1
        );

        var handler = new MergeSemanticTagsCommandHandler(_repoMock.Object);

        // Act
        Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().ContainKey("DestinationTagId");
        _repoMock.Verify(r => r.MergeTagsAsync(It.IsAny<long>(), It.IsAny<IReadOnlyList<long>>(), It.IsAny<long?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MergeSemanticTags_DestinationNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        var command = new MergeSemanticTagsCommand(
            DestinationTagId: 999,
            SourceTagIds: new List<long> { 11 },
            PerformedByUserId: 1
        );

        _repoMock.Setup(r => r.MergeTagsAsync(999, It.IsAny<IReadOnlyList<long>>(), 1, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException(nameof(SemanticTag), 999));

        var handler = new MergeSemanticTagsCommandHandler(_repoMock.Object);

        // Act
        Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task MergeSemanticTags_SourceTagNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        var command = new MergeSemanticTagsCommand(
            DestinationTagId: 10,
            SourceTagIds: new List<long> { 888 },
            PerformedByUserId: 1
        );

        _repoMock.Setup(r => r.MergeTagsAsync(10, It.IsAny<IReadOnlyList<long>>(), 1, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException(nameof(SemanticTag), 888));

        var handler = new MergeSemanticTagsCommandHandler(_repoMock.Object);

        // Act
        Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public void MergeSemanticTagsValidator_ValidAndInvalidInputs_ShouldValidateCorrectly()
    {
        var validator = new MergeSemanticTagsCommandValidator();

        var validCommand = new MergeSemanticTagsCommand(1, new List<long> { 2, 3 }, 1);
        validator.Validate(validCommand).IsValid.Should().BeTrue();

        var invalidDest = new MergeSemanticTagsCommand(0, new List<long> { 2, 3 }, 1);
        validator.Validate(invalidDest).IsValid.Should().BeFalse();

        var emptySources = new MergeSemanticTagsCommand(1, new List<long>(), 1);
        validator.Validate(emptySources).IsValid.Should().BeFalse();

        var selfMerge = new MergeSemanticTagsCommand(1, new List<long> { 1, 2 }, 1);
        validator.Validate(selfMerge).IsValid.Should().BeFalse();
    }
}

