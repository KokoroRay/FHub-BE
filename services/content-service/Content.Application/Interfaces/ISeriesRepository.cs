using Content.Application.DTOs.Series;
using Content.Application.Features.Queries.Series;
using Content.Domain.Entities;

namespace Content.Application.Interfaces;

/// <summary>
/// Repository contract for Series aggregate operations.
/// </summary>
public interface ISeriesRepository
{
    // ── Read ──────────────────────────────────────────────────────────────────

    /// <summary>Finds a non-deleted series by ID, including its items.</summary>
    Task<Series?> FindAsync(long seriesId, CancellationToken ct);

    // ── Write ─────────────────────────────────────────────────────────────────

    /// <summary>Stages a new series for insertion.</summary>
    void Add(Series series);

    /// <summary>Persists all pending changes on the series (metadata + items) atomically.</summary>
    Task SaveAsync(Series series, CancellationToken ct);

    /// <summary>Adds a single item and persists immediately.</summary>
    Task AddItemAsync(SeriesItem item, CancellationToken ct);

    /// <summary>Removes a single item by ID and persists immediately.</summary>
    Task RemoveItemAsync(long seriesItemId, CancellationToken ct);

    /// <summary>Replaces positions for all supplied items atomically.</summary>
    Task ReorderItemsAsync(long seriesId, IReadOnlyList<(long SeriesItemId, int NewPosition)> positions, CancellationToken ct);

    // ── List ──────────────────────────────────────────────────────────────────

    /// <summary>Returns a paginated list of series with optional filters.</summary>
    Task<SeriesPage> ListAsync(GetSeriesListQuery request, CancellationToken ct);
}
