using Content.Application.DTOs.Series;
using Content.Application.Features.Commands.Series;
using Content.Application.Features.Queries.Series;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using Moq;
using Xunit;

namespace Content.Tests;

/// <summary>
/// Unit tests for Series Management handler logic.
/// All tests use Moq for the repository; no EF Core or DB is involved.
/// </summary>
public sealed class SeriesHandlerTests
{
    private readonly Mock<ISeriesRepository> _repository = new();

    private SeriesCommandHandlers CommandHandlers =>
        new(_repository.Object, TimeProvider.System);

    private SeriesQueryHandlers QueryHandlers =>
        new(_repository.Object);

    // ─── Factories ──────────────────────────────────────────────────────────

    private static CreateSeriesRequest ValidCreateRequest(string? title = null) => new(
        title ?? "Lộ trình học Java Spring Boot từ cơ bản đến nâng cao",
        "Mô tả series học Spring Boot",
        null);

    private static UpdateSeriesRequest ValidUpdateRequest(string status = "DRAFT") => new(
        "Lộ trình học Java – cập nhật",
        "Mô tả mới",
        null,
        status);

    private Domain.Entities.Series CreateSampleSeries(
        long id = 1,
        long authorId = 100,
        string status = "DRAFT",
        bool deleted = false)
    {
        var series = new Domain.Entities.Series
        {
            SeriesId      = id,
            AuthorUserId  = authorId,
            Title         = "Test Series",
            Description   = "Mô tả",
            CoverImageUrl = null,
            Status        = status,
            PublishedAt   = status == "PUBLISHED" ? DateTime.UtcNow : null,
            CreatedAt     = DateTime.UtcNow,
            UpdatedAt     = DateTime.UtcNow,
            DeletedAt     = deleted ? DateTime.UtcNow : null
        };
        return series;
    }

    private static SeriesItem CreateSampleItem(
        long seriesId, long itemId = 1, long articleId = 10, int position = 1) =>
        new() { SeriesItemId = itemId, SeriesId = seriesId, ArticleId = articleId, Position = position, AddedAt = DateTime.UtcNow };


    // ─── Create Series ───────────────────────────────────────────────────────

    [Fact]
    public async Task Create_ValidRequest_ReturnsSeriesDetailDto()
    {
        _repository.Setup(r => r.Add(It.IsAny<Domain.Entities.Series>())).Verifiable();
        _repository.Setup(r => r.SaveAsync(It.IsAny<Domain.Entities.Series>(), default)).Returns(Task.CompletedTask);

        var result = await CommandHandlers.Handle(
            new CreateSeriesCommand(100, ValidCreateRequest()), default);

        Assert.NotNull(result);
        Assert.Equal("Lộ trình học Java Spring Boot từ cơ bản đến nâng cao", result.Title);
        Assert.Equal("DRAFT", result.Status);
        Assert.Equal(100L, result.AuthorUserId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_BlankTitle_ThrowsSeriesException(string title)
    {
        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            CommandHandlers.Handle(new CreateSeriesCommand(100, ValidCreateRequest(title)), default));
        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Fact]
    public async Task Create_TitleExceeds300Chars_ThrowsSeriesException()
    {
        var longTitle = new string('A', 301);
        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            CommandHandlers.Handle(new CreateSeriesCommand(100, ValidCreateRequest(longTitle)), default));
        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Fact]
    public async Task Create_TitleNormalized_StripsExtraWhitespace()
    {
        _repository.Setup(r => r.Add(It.IsAny<Domain.Entities.Series>())).Verifiable();
        _repository.Setup(r => r.SaveAsync(It.IsAny<Domain.Entities.Series>(), default)).Returns(Task.CompletedTask);

        var result = await CommandHandlers.Handle(
            new CreateSeriesCommand(100, ValidCreateRequest("  Tiêu  đề  series  ")), default);

        Assert.Equal("Tiêu đề series", result.Title);
    }

    // ─── Update Series ───────────────────────────────────────────────────────

    [Fact]
    public async Task Update_ValidRequest_ReturnsUpdatedDto()
    {
        var series = CreateSampleSeries();
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);
        _repository.Setup(r => r.SaveAsync(series, default)).Returns(Task.CompletedTask);

        var result = await CommandHandlers.Handle(
            new UpdateSeriesCommand(100, 1, ValidUpdateRequest("PUBLISHED")), default);

        Assert.Equal("Lộ trình học Java – cập nhật", result.Title);
        Assert.Equal("PUBLISHED", result.Status);
        Assert.NotNull(result.PublishedAt);
    }

    [Fact]
    public async Task Update_NotFound_ThrowsSeriesException()
    {
        _repository.Setup(r => r.FindAsync(999, default)).ReturnsAsync((Domain.Entities.Series?)null);

        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            CommandHandlers.Handle(new UpdateSeriesCommand(100, 999, ValidUpdateRequest()), default));
        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task Update_WrongAuthor_ThrowsForbiddenException()
    {
        var series = CreateSampleSeries(authorId: 999);
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);

        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            CommandHandlers.Handle(new UpdateSeriesCommand(100, 1, ValidUpdateRequest()), default));
        Assert.Equal("FORBIDDEN", ex.Code);
    }

    [Theory]
    [InlineData("INVALID")]
    [InlineData("ARCHIVED")]
    public async Task Update_InvalidStatus_ThrowsSeriesException(string status)
    {
        var series = CreateSampleSeries();
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);

        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            CommandHandlers.Handle(new UpdateSeriesCommand(100, 1, ValidUpdateRequest(status)), default));
        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Fact]
    public async Task Update_PublishedToDraft_ClearsPublishedAt()
    {
        var series = CreateSampleSeries(status: "PUBLISHED");
        series.PublishedAt = DateTime.UtcNow;
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);
        _repository.Setup(r => r.SaveAsync(series, default)).Returns(Task.CompletedTask);

        var result = await CommandHandlers.Handle(
            new UpdateSeriesCommand(100, 1, ValidUpdateRequest("DRAFT")), default);

        Assert.Null(result.PublishedAt);
        Assert.Equal("DRAFT", result.Status);
    }

    // ─── Add Content to Series ───────────────────────────────────────────────

    [Fact]
    public async Task AddItem_ValidArticle_ReturnsUpdatedSeries()
    {
        // Use a fresh mock to avoid state leakage from other tests
        var repo = new Mock<ISeriesRepository>();
        var handlers = new SeriesCommandHandlers(repo.Object, TimeProvider.System);

        var series    = CreateSampleSeries();
        var refreshed = CreateSampleSeries();
        refreshed.SeriesItems.Add(new SeriesItem
        {
            SeriesItemId = 10, SeriesId = 1, ArticleId = 10, Position = 1, AddedAt = DateTime.UtcNow
        });

        repo.SetupSequence(r => r.FindAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(series)
            .ReturnsAsync(refreshed);
        repo.Setup(r => r.AddItemAsync(It.IsAny<SeriesItem>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await handlers.Handle(
            new AddSeriesItemCommand(100, 1, new AddSeriesItemRequest("ARTICLE", 10)), default);

        Assert.NotNull(result);
        Assert.Single(result.Items);
        Assert.Equal("ARTICLE", result.Items[0].ContentType);
    }

    [Fact]
    public async Task AddItem_InvalidContentType_ThrowsSeriesException()
    {
        var series = CreateSampleSeries();
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);

        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            CommandHandlers.Handle(
                new AddSeriesItemCommand(100, 1, new AddSeriesItemRequest("VIDEO", 10)), default));
        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Fact]
    public async Task AddItem_InvalidContentId_ThrowsSeriesException()
    {
        var series = CreateSampleSeries();
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);

        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            CommandHandlers.Handle(
                new AddSeriesItemCommand(100, 1, new AddSeriesItemRequest("ARTICLE", 0)), default));
        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Fact]
    public async Task AddItem_DuplicateArticle_ThrowsConflictException()
    {
        var series = CreateSampleSeries();
        series.SeriesItems.Add(CreateSampleItem(1, articleId: 10));
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);

        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            CommandHandlers.Handle(
                new AddSeriesItemCommand(100, 1, new AddSeriesItemRequest("ARTICLE", 10)), default));
        Assert.Equal("CONFLICT", ex.Code);
    }

    [Fact]
    public async Task AddItem_WrongAuthor_ThrowsForbiddenException()
    {
        var series = CreateSampleSeries(authorId: 999);
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);

        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            CommandHandlers.Handle(
                new AddSeriesItemCommand(100, 1, new AddSeriesItemRequest("ARTICLE", 10)), default));
        Assert.Equal("FORBIDDEN", ex.Code);
    }

    // ─── Remove Content from Series ──────────────────────────────────────────

    [Fact]
    public async Task RemoveItem_ValidItem_CallsRepository()
    {
        var series = CreateSampleSeries();
        series.SeriesItems.Add(CreateSampleItem(1, itemId: 5));

        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);
        _repository.Setup(r => r.RemoveItemAsync(5, default)).Returns(Task.CompletedTask);

        await CommandHandlers.Handle(new RemoveSeriesItemCommand(100, 1, 5), default);

        _repository.Verify(r => r.RemoveItemAsync(5, default), Times.Once);
    }

    [Fact]
    public async Task RemoveItem_ItemNotInSeries_ThrowsNotFoundException()
    {
        var series = CreateSampleSeries();
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);

        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            CommandHandlers.Handle(new RemoveSeriesItemCommand(100, 1, 999), default));
        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task RemoveItem_WrongAuthor_ThrowsForbiddenException()
    {
        var series = CreateSampleSeries(authorId: 999);
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);

        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            CommandHandlers.Handle(new RemoveSeriesItemCommand(100, 1, 5), default));
        Assert.Equal("FORBIDDEN", ex.Code);
    }

    // ─── Reorder Series Items ────────────────────────────────────────────────

    [Fact]
    public async Task Reorder_ValidPositions_CallsRepository()
    {
        var series = CreateSampleSeries();
        series.SeriesItems.Add(CreateSampleItem(1, itemId: 1, position: 1));
        series.SeriesItems.Add(CreateSampleItem(1, itemId: 2, position: 2));

        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);
        _repository.Setup(r => r.ReorderItemsAsync(1, It.IsAny<IReadOnlyList<(long, int)>>(), default))
            .Returns(Task.CompletedTask);
        _repository.Setup(r => r.FindAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(series);

        var req = new ReorderSeriesItemsRequest(new List<SeriesItemPositionRequest>
        {
            new(1, 2),
            new(2, 1)
        });

        var result = await CommandHandlers.Handle(
            new ReorderSeriesItemsCommand(100, 1, req), default);

        _repository.Verify(r => r.ReorderItemsAsync(1, It.IsAny<IReadOnlyList<(long, int)>>(), default), Times.Once);
    }

    [Fact]
    public async Task Reorder_DuplicatePositions_ThrowsSeriesException()
    {
        var series = CreateSampleSeries();
        series.SeriesItems.Add(CreateSampleItem(1, itemId: 1));
        series.SeriesItems.Add(CreateSampleItem(1, itemId: 2, position: 2));
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);

        var req = new ReorderSeriesItemsRequest(new List<SeriesItemPositionRequest>
        {
            new(1, 1),
            new(2, 1)  // Duplicate position
        });

        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            CommandHandlers.Handle(new ReorderSeriesItemsCommand(100, 1, req), default));
        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Fact]
    public async Task Reorder_ZeroPosition_ThrowsSeriesException()
    {
        var series = CreateSampleSeries();
        series.SeriesItems.Add(CreateSampleItem(1, itemId: 1));
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);

        var req = new ReorderSeriesItemsRequest(new List<SeriesItemPositionRequest>
        {
            new(1, 0)   // Position < 1
        });

        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            CommandHandlers.Handle(new ReorderSeriesItemsCommand(100, 1, req), default));
        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    [Fact]
    public async Task Reorder_ItemIdNotInSeries_ThrowsSeriesException()
    {
        var series = CreateSampleSeries();
        series.SeriesItems.Add(CreateSampleItem(1, itemId: 1));
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);

        var req = new ReorderSeriesItemsRequest(new List<SeriesItemPositionRequest>
        {
            new(999, 1)   // Unknown item ID
        });

        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            CommandHandlers.Handle(new ReorderSeriesItemsCommand(100, 1, req), default));
        Assert.Equal("VALIDATION_ERROR", ex.Code);
    }

    // ─── Delete Series ───────────────────────────────────────────────────────

    [Fact]
    public async Task Delete_ValidSeries_SoftDeletes()
    {
        var series = CreateSampleSeries();
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);
        _repository.Setup(r => r.SaveAsync(series, default)).Returns(Task.CompletedTask);

        await CommandHandlers.Handle(new DeleteSeriesCommand(100, 1), default);

        Assert.NotNull(series.DeletedAt);
        _repository.Verify(r => r.SaveAsync(series, default), Times.Once);
    }

    [Fact]
    public async Task Delete_NotFound_ThrowsSeriesException()
    {
        _repository.Setup(r => r.FindAsync(999, default)).ReturnsAsync((Domain.Entities.Series?)null);

        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            CommandHandlers.Handle(new DeleteSeriesCommand(100, 999), default));
        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task Delete_WrongAuthor_ThrowsForbiddenException()
    {
        var series = CreateSampleSeries(authorId: 999);
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);

        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            CommandHandlers.Handle(new DeleteSeriesCommand(100, 1), default));
        Assert.Equal("FORBIDDEN", ex.Code);
    }

    // ─── Get Series Detail (Query) ───────────────────────────────────────────

    [Fact]
    public async Task GetDetail_PublishedSeries_NonAuthorCanView()
    {
        var series = CreateSampleSeries(authorId: 999, status: "PUBLISHED");
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);

        var result = await QueryHandlers.Handle(new GetSeriesDetailQuery(100, 1), default);

        Assert.NotNull(result);
        Assert.Equal("PUBLISHED", result.Status);
    }

    [Fact]
    public async Task GetDetail_DraftSeries_NonAuthorGetsNotFound()
    {
        var series = CreateSampleSeries(authorId: 999, status: "DRAFT");
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);

        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            QueryHandlers.Handle(new GetSeriesDetailQuery(100, 1), default));
        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task GetDetail_AuthorCanViewOwnDraft()
    {
        var series = CreateSampleSeries(authorId: 100, status: "DRAFT");
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);

        var result = await QueryHandlers.Handle(new GetSeriesDetailQuery(100, 1), default);

        Assert.NotNull(result);
        Assert.Equal("DRAFT", result.Status);
    }

    [Fact]
    public async Task GetDetail_NotFound_ThrowsSeriesException()
    {
        _repository.Setup(r => r.FindAsync(999, default)).ReturnsAsync((Domain.Entities.Series?)null);

        var ex = await Assert.ThrowsAsync<SeriesException>(() =>
            QueryHandlers.Handle(new GetSeriesDetailQuery(100, 999), default));
        Assert.Equal("NOT_FOUND", ex.Code);
    }

    [Fact]
    public async Task GetDetail_ItemsOrderedByPosition()
    {
        var series = CreateSampleSeries();
        series.SeriesItems.Add(new SeriesItem { SeriesItemId = 2, SeriesId = 1, ArticleId = 20, Position = 2, AddedAt = DateTime.UtcNow });
        series.SeriesItems.Add(new SeriesItem { SeriesItemId = 1, SeriesId = 1, ArticleId = 10, Position = 1, AddedAt = DateTime.UtcNow });
        _repository.Setup(r => r.FindAsync(1, default)).ReturnsAsync(series);

        var result = await QueryHandlers.Handle(new GetSeriesDetailQuery(100, 1), default);

        Assert.Equal(1, result.Items[0].Position);
        Assert.Equal(2, result.Items[1].Position);
    }
}

