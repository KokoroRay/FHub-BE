using Content.Application.DTOs.Series;
using Content.Application.Interfaces;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Queries.Series;

public sealed class SeriesQueryHandlers(ISeriesRepository repository) :
    IRequestHandler<GetSeriesListQuery, SeriesPage>,
    IRequestHandler<GetSeriesDetailQuery, SeriesDetailDto>
{
    // ─── List ─────────────────────────────────────────────────────────────────

    public Task<SeriesPage> Handle(GetSeriesListQuery request, CancellationToken ct) =>
        repository.ListAsync(request, ct);

    // ─── Detail ───────────────────────────────────────────────────────────────

    public async Task<SeriesDetailDto> Handle(GetSeriesDetailQuery request, CancellationToken ct)
    {
        var series = await repository.FindAsync(request.SeriesId, ct);

        if (series is null)
            throw new SeriesException("NOT_FOUND", "Series not found.");

        // Non-author can only see PUBLISHED series
        if (series.AuthorUserId != request.UserId && series.Status != "PUBLISHED")
            throw new SeriesException("NOT_FOUND", "Series not found.");

        return new SeriesDetailDto(
            series.SeriesId,
            series.AuthorUserId,
            series.Title,
            series.Description,
            series.CoverImageUrl,
            series.Status,
            series.PublishedAt,
            series.CreatedAt,
            series.UpdatedAt,
            series.SeriesItems
                .Where(i => i.Article?.DeletedAt == null && i.Workflow?.DeletedAt == null && i.Question?.DeletedAt == null)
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
    }
}
