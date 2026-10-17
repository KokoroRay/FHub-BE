using Content.Application.DTOs.Series;
using MediatR;

namespace Content.Application.Features.Queries.Series;

/// <summary>Get a paginated list of series with optional filters.</summary>
public record GetSeriesListQuery(
    long UserId,
    bool Mine = false,
    string? Search = null,
    int PageNumber = 1,
    int PageSize = 20,
    string? SortBy = null) : IRequest<SeriesPage>;

/// <summary>Get the full detail of a series including all items.</summary>
public record GetSeriesDetailQuery(
    long UserId,
    long SeriesId) : IRequest<SeriesDetailDto>;
