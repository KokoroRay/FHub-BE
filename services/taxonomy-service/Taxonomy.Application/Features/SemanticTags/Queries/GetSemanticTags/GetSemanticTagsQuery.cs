using MediatR;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.SemanticTags;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.SemanticTags.Queries.GetSemanticTags;

public record GetSemanticTagsQuery(
    string? Search,
    string? Status,
    bool? IsAiGenerated,
    string? SortBy,
    string? SortDir,
    int PageNumber = 1,
    int PageSize = 20
) : IRequest<PagedResult<SemanticTagDto>>;

public sealed class GetSemanticTagsQueryHandler : IRequestHandler<GetSemanticTagsQuery, PagedResult<SemanticTagDto>>
{
    private readonly ISemanticTagRepository _repository;

    public GetSemanticTagsQueryHandler(ISemanticTagRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResult<SemanticTagDto>> Handle(GetSemanticTagsQuery request, CancellationToken cancellationToken)
    {
        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 20 : (request.PageSize > 100 ? 100 : request.PageSize);

        var (items, totalCount, usageCounts) = await _repository.GetPagedAsync(
            request.Search,
            request.Status,
            request.IsAiGenerated,
            request.SortBy,
            request.SortDir,
            pageNumber,
            pageSize,
            cancellationToken);

        var dtos = items.Select(t => new SemanticTagDto
        {
            SemanticTagId = t.SemanticTagId,
            TagName = t.TagName,
            NormalizedName = t.NormalizedName,
            Description = t.Description,
            CreatedByUserId = t.CreatedByUserId,
            IsAiGenerated = t.IsAiGenerated,
            Status = t.Status,
            UsageCount = usageCounts.TryGetValue(t.SemanticTagId, out var count) ? count : 0,
            CreatedAt = t.CreatedAt,
            UpdatedAt = t.UpdatedAt
        }).ToList();

        return PagedResult<SemanticTagDto>.Create(dtos, totalCount, pageNumber, pageSize);
    }
}
