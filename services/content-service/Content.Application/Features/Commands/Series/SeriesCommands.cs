using Content.Application.DTOs.Series;
using MediatR;

namespace Content.Application.Features.Commands.Series;

/// <summary>Create a new series in DRAFT status.</summary>
public record CreateSeriesCommand(
    long UserId,
    CreateSeriesRequest Request) : IRequest<SeriesDetailDto>;

/// <summary>Update series metadata (title, description, cover, status).</summary>
public record UpdateSeriesCommand(
    long UserId,
    long SeriesId,
    UpdateSeriesRequest Request) : IRequest<SeriesDetailDto>;

/// <summary>Add an Article or Workflow to a series.</summary>
public record AddSeriesItemCommand(
    long UserId,
    long SeriesId,
    AddSeriesItemRequest Request) : IRequest<SeriesDetailDto>;

/// <summary>Remove a content item from a series.</summary>
public record RemoveSeriesItemCommand(
    long UserId,
    long SeriesId,
    long SeriesItemId) : IRequest;

/// <summary>Atomically reorder all items in a series.</summary>
public record ReorderSeriesItemsCommand(
    long UserId,
    long SeriesId,
    ReorderSeriesItemsRequest Request) : IRequest<SeriesDetailDto>;

/// <summary>Soft-delete a series.</summary>
public record DeleteSeriesCommand(
    long UserId,
    long SeriesId) : IRequest;
