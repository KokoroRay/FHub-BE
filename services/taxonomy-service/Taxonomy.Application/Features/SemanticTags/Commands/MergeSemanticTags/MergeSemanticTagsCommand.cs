using MediatR;
using Taxonomy.Application.DTOs.SemanticTags;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.SemanticTags.Commands.MergeSemanticTags;

// Command gộp nhiều thẻ ngữ nghĩa nguồn vào một thẻ đích
public record MergeSemanticTagsCommand(
    long DestinationTagId,
    List<long> SourceTagIds,
    long? PerformedByUserId
) : IRequest<MergeSemanticTagsResultDto>;

// Handler xử lý gộp các thẻ ngữ nghĩa nguồn vào thẻ đích
public sealed class MergeSemanticTagsCommandHandler : IRequestHandler<MergeSemanticTagsCommand, MergeSemanticTagsResultDto>
{
    private readonly ISemanticTagRepository _repository;

    public MergeSemanticTagsCommandHandler(ISemanticTagRepository repository)
    {
        _repository = repository;
    }

    public async Task<MergeSemanticTagsResultDto> Handle(MergeSemanticTagsCommand request, CancellationToken cancellationToken)
    {
        // Kiểm tra ID thẻ đích, danh sách thẻ nguồn và đảm bảo thẻ đích không nằm trong danh sách nguồn
        if (request.DestinationTagId <= 0)
            throw new ValidationException(nameof(request.DestinationTagId), "ID thẻ đích không hợp lệ.");

        if (request.SourceTagIds == null || request.SourceTagIds.Count == 0)
            throw new ValidationException(nameof(request.SourceTagIds), "Danh sách thẻ nguồn cần gộp không được để trống.");

        if (request.SourceTagIds.Contains(request.DestinationTagId))
            throw new ValidationException(nameof(request.SourceTagIds), "Thẻ đích không được nằm trong danh sách thẻ nguồn cần gộp.");

        // Ủy quyền cho repository thực hiện gộp thẻ và chuyển các liên kết trong transaction
        return await _repository.MergeTagsAsync(
            request.DestinationTagId,
            request.SourceTagIds,
            request.PerformedByUserId,
            cancellationToken);
    }
}
