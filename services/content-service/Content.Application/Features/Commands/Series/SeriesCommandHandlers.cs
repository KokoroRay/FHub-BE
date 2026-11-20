using Content.Application.DTOs.Series;
using Content.Application.Interfaces;
using Content.Application.Validators.Series;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Commands.Series;

public sealed class SeriesCommandHandlers(
    ISeriesRepository repository,
    TimeProvider clock) :
    IRequestHandler<CreateSeriesCommand, SeriesDetailDto>,
    IRequestHandler<UpdateSeriesCommand, SeriesDetailDto>,
    IRequestHandler<AddSeriesItemCommand, SeriesDetailDto>,
    IRequestHandler<RemoveSeriesItemCommand>,
    IRequestHandler<ReorderSeriesItemsCommand, SeriesDetailDto>,
    IRequestHandler<DeleteSeriesCommand>
{
    private DateTime Now => DateTime.SpecifyKind(clock.GetUtcNow().UtcDateTime, DateTimeKind.Unspecified);

    // ─── Helper: load & guard ─────────────────────────────────────────────────

    private async Task<Domain.Entities.Series> LoadAndGuardAsync(
        long seriesId, long userId, CancellationToken ct)
    {
        var series = await repository.FindAsync(seriesId, ct);
        if (series is null)
            throw new SeriesException("NOT_FOUND", "Series not found.");
        if (series.AuthorUserId != userId)
            throw new SeriesException("FORBIDDEN", "Only the author can modify this series.");
        return series;
    }

    // ─── Helper: Map to DTO ───────────────────────────────────────────────────

    private static SeriesDetailDto Map(Domain.Entities.Series s) => new(
        s.SeriesId,
        s.AuthorUserId,
        s.Title,
        s.Description,
        s.CoverImageUrl,
        s.Status,
        s.PublishedAt,
        s.CreatedAt,
        s.UpdatedAt,
        s.SeriesItems
            .OrderBy(i => i.Position)
            .Select(i => new SeriesItemDto(
                i.SeriesItemId,
                i.SeriesId,
                i.ArticleId.HasValue ? "ARTICLE" : i.WorkflowId.HasValue ? "WORKFLOW" : "QUESTION",
                i.ArticleId ?? i.WorkflowId ?? i.QuestionId ?? 0,
                i.Position,
                i.AddedAt,
                i.Article?.Title ?? i.Workflow?.Title ?? i.Question?.Title))
            .ToList());

    // ─── 1. Create Series ─────────────────────────────────────────────────────

    public async Task<SeriesDetailDto> Handle(CreateSeriesCommand request, CancellationToken ct)
    {
        var req = request.Request;

        if (!SeriesTextRules.IsTitleValid(req.Title, out var titleError))
            throw new SeriesException("VALIDATION_ERROR", titleError);

        var series = new Domain.Entities.Series
        {
            AuthorUserId  = request.UserId,
            Title         = SeriesTextRules.NormalizeSingleLine(req.Title),
            Description   = string.IsNullOrWhiteSpace(req.Description) ? null : req.Description.Trim(),
            CoverImageUrl = string.IsNullOrWhiteSpace(req.CoverImageUrl) ? null : req.CoverImageUrl.Trim(),
            Status        = "DRAFT",
            PublishedAt   = null,
            CreatedAt     = Now,
            UpdatedAt     = Now
        };

        repository.Add(series);
        await repository.SaveAsync(series, ct);
        return Map(series);
    }

    // ─── 2. Update Series Metadata ────────────────────────────────────────────

    public async Task<SeriesDetailDto> Handle(UpdateSeriesCommand request, CancellationToken ct)
    {
        var req    = request.Request;
        var series = await LoadAndGuardAsync(request.SeriesId, request.UserId, ct);

        if (!SeriesTextRules.IsTitleValid(req.Title, out var titleError))
            throw new SeriesException("VALIDATION_ERROR", titleError);

        if (!SeriesTextRules.IsStatusValid(req.Status, out var statusError))
            throw new SeriesException("VALIDATION_ERROR", statusError);

        series.Title         = SeriesTextRules.NormalizeSingleLine(req.Title);
        series.Description   = string.IsNullOrWhiteSpace(req.Description) ? null : req.Description.Trim();
        series.CoverImageUrl = string.IsNullOrWhiteSpace(req.CoverImageUrl) ? null : req.CoverImageUrl.Trim();
        series.UpdatedAt     = Now;

        // Manage PublishedAt when status changes
        if (req.Status == "PUBLISHED" && series.Status != "PUBLISHED")
            series.PublishedAt = series.PublishedAt ?? Now;
        else if (req.Status == "DRAFT")
            series.PublishedAt = null;

        series.Status = req.Status.ToUpperInvariant();

        await repository.SaveAsync(series, ct);
        return Map(series);
    }

    // ─── 3. Add Content to Series ─────────────────────────────────────────────

    public async Task<SeriesDetailDto> Handle(AddSeriesItemCommand request, CancellationToken ct)
    {
        var req    = request.Request;
        var series = await LoadAndGuardAsync(request.SeriesId, request.UserId, ct);

        var contentType = req.ContentType.Trim().ToUpperInvariant();
        if (!SeriesTextRules.IsContentTypeValid(contentType, out var typeError))
            throw new SeriesException("VALIDATION_ERROR", typeError);

        if (req.ContentId <= 0)
            throw new SeriesException("VALIDATION_ERROR", "ContentId must be a positive integer.");

        // Check for duplicate
        bool alreadyAdded = contentType switch
        {
            "ARTICLE"  => series.SeriesItems.Any(i => i.ArticleId == req.ContentId),
            "WORKFLOW" => series.SeriesItems.Any(i => i.WorkflowId == req.ContentId),
            "QUESTION" => series.SeriesItems.Any(i => i.QuestionId == req.ContentId),
            _          => false
        };

        if (alreadyAdded)
            throw new SeriesException("CONFLICT", "This content item is already in the series.");

        var nextPosition = series.SeriesItems.Any()
            ? series.SeriesItems.Max(i => i.Position) + 1
            : 1;

        var item = new SeriesItem
        {
            SeriesId   = series.SeriesId,
            ArticleId  = contentType == "ARTICLE"  ? req.ContentId : null,
            WorkflowId = contentType == "WORKFLOW" ? req.ContentId : null,
            QuestionId = contentType == "QUESTION" ? req.ContentId : null,
            Position   = nextPosition,
            AddedAt    = Now
        };

        await repository.AddItemAsync(item, ct);

        // Reload series to get fresh items list
        var refreshed = await repository.FindAsync(series.SeriesId, ct)
            ?? throw new SeriesException("NOT_FOUND", "Series not found after item addition.");
        return Map(refreshed);
    }

    // ─── 4. Remove Content from Series ────────────────────────────────────────

    public async Task Handle(RemoveSeriesItemCommand request, CancellationToken ct)
    {
        var series = await LoadAndGuardAsync(request.SeriesId, request.UserId, ct);

        var item = series.SeriesItems.FirstOrDefault(i => i.SeriesItemId == request.SeriesItemId);
        if (item is null)
            throw new SeriesException("NOT_FOUND", "Series item not found.");

        await repository.RemoveItemAsync(request.SeriesItemId, ct);
    }

    // ─── 5. Reorder Series Items ──────────────────────────────────────────────

    public async Task<SeriesDetailDto> Handle(ReorderSeriesItemsCommand request, CancellationToken ct)
    {
        var req    = request.Request;
        var series = await LoadAndGuardAsync(request.SeriesId, request.UserId, ct);

        if (req.Items is null || req.Items.Count == 0)
            throw new SeriesException("VALIDATION_ERROR", "Reorder list must contain at least one item.");

        // Validate all supplied IDs belong to this series
        var seriesItemIds = series.SeriesItems.Select(i => i.SeriesItemId).ToHashSet();
        var invalidIds = req.Items.Select(i => i.SeriesItemId).Where(id => !seriesItemIds.Contains(id)).ToList();
        if (invalidIds.Count > 0)
            throw new SeriesException("VALIDATION_ERROR",
                $"Series item IDs not found in this series: {string.Join(", ", invalidIds)}.");

        // Validate positions are positive and unique
        if (req.Items.Any(i => i.NewPosition < 1))
            throw new SeriesException("VALIDATION_ERROR", "All positions must be >= 1.");

        var duplicatePositions = req.Items
            .GroupBy(i => i.NewPosition)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();
        if (duplicatePositions.Count > 0)
            throw new SeriesException("VALIDATION_ERROR",
                $"Duplicate positions detected: {string.Join(", ", duplicatePositions)}.");

        var positions = req.Items.Select(i => (i.SeriesItemId, i.NewPosition)).ToList();
        await repository.ReorderItemsAsync(series.SeriesId, positions, ct);

        var refreshed = await repository.FindAsync(series.SeriesId, ct)
            ?? throw new SeriesException("NOT_FOUND", "Series not found after reorder.");
        return Map(refreshed);
    }

    // ─── 6. Delete Series ─────────────────────────────────────────────────────

    public async Task Handle(DeleteSeriesCommand request, CancellationToken ct)
    {
        var series = await LoadAndGuardAsync(request.SeriesId, request.UserId, ct);
        series.DeletedAt = Now;
        series.UpdatedAt = Now;
        await repository.SaveAsync(series, ct);
    }
}
