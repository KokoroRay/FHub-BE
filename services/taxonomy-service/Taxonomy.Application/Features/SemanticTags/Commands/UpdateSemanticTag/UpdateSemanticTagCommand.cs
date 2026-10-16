using MediatR;
using Taxonomy.Application.Common;
using Taxonomy.Application.DTOs.SemanticTags;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.SemanticTags.Commands.UpdateSemanticTag;

public record UpdateSemanticTagCommand(
    long SemanticTagId,
    string TagName,
    string? Description,
    string? Status,
    long? UpdatedByUserId
) : IRequest<SemanticTagDto>;

public sealed class UpdateSemanticTagCommandHandler : IRequestHandler<UpdateSemanticTagCommand, SemanticTagDto>
{
    private readonly ISemanticTagRepository _repository;

    public UpdateSemanticTagCommandHandler(ISemanticTagRepository repository)
    {
        _repository = repository;
    }

    public async Task<SemanticTagDto> Handle(UpdateSemanticTagCommand request, CancellationToken cancellationToken)
    {
        if (request.SemanticTagId <= 0)
            throw new ValidationException(nameof(request.SemanticTagId), "ID thẻ ngữ nghĩa không hợp lệ.");

        if (string.IsNullOrWhiteSpace(request.TagName))
            throw new ValidationException(nameof(request.TagName), "Tên thẻ ngữ nghĩa không được để trống.");

        var existingTag = await _repository.GetByIdAsync(request.SemanticTagId, cancellationToken);
        if (existingTag == null)
            throw new NotFoundException(nameof(SemanticTag), request.SemanticTagId);

        var normalized = TagNormalizationHelper.Normalize(request.TagName);
        if (string.IsNullOrWhiteSpace(normalized))
            throw new ValidationException(nameof(request.TagName), "Tên thẻ sau khi chuẩn hóa không hợp lệ.");

        // Check duplicate with other tags (exclude current tag ID)
        if (await _repository.ExistsNormalizedNameAsync(normalized, request.SemanticTagId, cancellationToken))
            throw new ConflictException($"Thẻ ngữ nghĩa với tên chuẩn hóa '{normalized}' đã tồn tại trong hệ thống.");

        var status = string.IsNullOrWhiteSpace(request.Status) ? existingTag.Status : request.Status.Trim().ToUpperInvariant();
        if (status != "ACTIVE" && status != "PENDING" && status != "INACTIVE")
        {
            throw new ValidationException(nameof(request.Status), "Trạng thái thẻ chỉ có thể là ACTIVE, PENDING hoặc INACTIVE.");
        }

        existingTag.TagName = request.TagName.Trim();
        existingTag.NormalizedName = normalized;
        existingTag.Description = request.Description?.Trim();
        existingTag.Status = status;
        existingTag.UpdatedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(existingTag, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        var (totalUsage, _, _) = await _repository.GetUsageCountsAsync(existingTag.SemanticTagId, cancellationToken);

        return new SemanticTagDto
        {
            SemanticTagId = existingTag.SemanticTagId,
            TagName = existingTag.TagName,
            NormalizedName = existingTag.NormalizedName,
            Description = existingTag.Description,
            CreatedByUserId = existingTag.CreatedByUserId,
            IsAiGenerated = existingTag.IsAiGenerated,
            Status = existingTag.Status,
            UsageCount = totalUsage,
            CreatedAt = existingTag.CreatedAt,
            UpdatedAt = existingTag.UpdatedAt
        };
    }
}
