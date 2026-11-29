using MediatR;
using Taxonomy.Application.Common;
using Taxonomy.Application.DTOs.SemanticTags;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.SemanticTags.Commands.UpdateSemanticTag;

// Command cập nhật thông tin thẻ ngữ nghĩa (SemanticTag)
public record UpdateSemanticTagCommand(
    long SemanticTagId,
    string TagName,
    string? Description,
    string? Status,
    long? UpdatedByUserId
) : IRequest<SemanticTagDto>;

// Handler xử lý cập nhật thẻ ngữ nghĩa
public sealed class UpdateSemanticTagCommandHandler : IRequestHandler<UpdateSemanticTagCommand, SemanticTagDto>
{
    private readonly ISemanticTagRepository _repository;

    public UpdateSemanticTagCommandHandler(ISemanticTagRepository repository)
    {
        _repository = repository;
    }

    public async Task<SemanticTagDto> Handle(UpdateSemanticTagCommand request, CancellationToken cancellationToken)
    {
        // Kiểm tra ID và tên thẻ đầu vào hợp lệ
        if (request.SemanticTagId <= 0)
            throw new ValidationException(nameof(request.SemanticTagId), "ID thẻ ngữ nghĩa không hợp lệ.");

        if (string.IsNullOrWhiteSpace(request.TagName))
            throw new ValidationException(nameof(request.TagName), "Tên thẻ ngữ nghĩa không được để trống.");

        // Tìm thẻ hiện có trong cơ sở dữ liệu
        var existingTag = await _repository.GetByIdAsync(request.SemanticTagId, cancellationToken);
        if (existingTag == null)
            throw new NotFoundException(nameof(SemanticTag), request.SemanticTagId);

        // Chuẩn hóa tên thẻ mới sang slug
        var normalized = TagNormalizationHelper.Normalize(request.TagName);
        if (string.IsNullOrWhiteSpace(normalized))
            throw new ValidationException(nameof(request.TagName), "Tên thẻ sau khi chuẩn hóa không hợp lệ.");

        // Kiểm tra trùng tên chuẩn hóa với các thẻ khác (loại trừ chính thẻ đang sửa)
        if (await _repository.ExistsNormalizedNameAsync(normalized, request.SemanticTagId, cancellationToken))
            throw new ConflictException($"Thẻ ngữ nghĩa với tên chuẩn hóa '{normalized}' đã tồn tại trong hệ thống.");

        // Kiểm tra trạng thái thẻ hợp lệ
        var status = string.IsNullOrWhiteSpace(request.Status) ? existingTag.Status : request.Status.Trim().ToUpperInvariant();
        if (status != "ACTIVE" && status != "PENDING" && status != "INACTIVE")
        {
            throw new ValidationException(nameof(request.Status), "Trạng thái thẻ chỉ có thể là ACTIVE, PENDING hoặc INACTIVE.");
        }

        // Cập nhật thuộc tính thẻ và lưu thay đổi
        existingTag.TagName = request.TagName.Trim();
        existingTag.NormalizedName = normalized;
        existingTag.Description = request.Description?.Trim();
        existingTag.Status = status;
        existingTag.UpdatedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(existingTag, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        // Lấy tổng lượt sử dụng hiện tại để trả về kèm DTO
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
