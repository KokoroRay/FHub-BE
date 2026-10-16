using MediatR;
using Taxonomy.Application.DTOs.SemanticTags;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.SemanticTags.Queries.GetSemanticTagById;

public record GetSemanticTagByIdQuery(long SemanticTagId) : IRequest<SemanticTagDetailDto>;

public sealed class GetSemanticTagByIdQueryHandler : IRequestHandler<GetSemanticTagByIdQuery, SemanticTagDetailDto>
{
    private readonly ISemanticTagRepository _repository;

    public GetSemanticTagByIdQueryHandler(ISemanticTagRepository repository)
    {
        _repository = repository;
    }

    public async Task<SemanticTagDetailDto> Handle(GetSemanticTagByIdQuery request, CancellationToken cancellationToken)
    {
        if (request.SemanticTagId <= 0)
            throw new ValidationException(nameof(request.SemanticTagId), "ID thẻ ngữ nghĩa không hợp lệ.");

        var tag = await _repository.GetByIdAsync(request.SemanticTagId, cancellationToken);
        if (tag == null)
            throw new NotFoundException(nameof(SemanticTag), request.SemanticTagId);

        var (totalUsage, courseUsage, contentUsage) = await _repository.GetUsageCountsAsync(request.SemanticTagId, cancellationToken);

        return new SemanticTagDetailDto
        {
            SemanticTagId = tag.SemanticTagId,
            TagName = tag.TagName,
            NormalizedName = tag.NormalizedName,
            Description = tag.Description,
            CreatedByUserId = tag.CreatedByUserId,
            IsAiGenerated = tag.IsAiGenerated,
            Status = tag.Status,
            UsageCount = totalUsage,
            CourseNodeUsageCount = courseUsage,
            ContentUsageCount = contentUsage,
            CreatedAt = tag.CreatedAt,
            UpdatedAt = tag.UpdatedAt
        };
    }
}
