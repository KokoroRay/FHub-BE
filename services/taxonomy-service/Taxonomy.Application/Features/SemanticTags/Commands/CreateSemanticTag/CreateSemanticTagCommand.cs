using MediatR;
using Taxonomy.Application.Common;
using Taxonomy.Application.DTOs.SemanticTags;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.SemanticTags.Commands.CreateSemanticTag;

// Command tạo mới thẻ ngữ nghĩa (SemanticTag)
public record CreateSemanticTagCommand(
    string TagName,
    string? Description,
    bool IsAiGenerated,
    string Status,
    long? CreatedByUserId
) : IRequest<SemanticTagDto>;

// Handler xử lý tạo mới thẻ ngữ nghĩa
public sealed class CreateSemanticTagCommandHandler : IRequestHandler<CreateSemanticTagCommand, SemanticTagDto>
{
    private readonly ISemanticTagRepository _repository;

    public CreateSemanticTagCommandHandler(ISemanticTagRepository repository)
    {
        _repository = repository;
    }

    public async Task<SemanticTagDto> Handle(CreateSemanticTagCommand request, CancellationToken cancellationToken)
    {
        // Kiểm tra tên thẻ đầu vào và chuẩn hóa sang dạng slug
        if (string.IsNullOrWhiteSpace(request.TagName))
            throw new ValidationException(nameof(request.TagName), "Tên thẻ ngữ nghĩa không được để trống.");

        var normalized = TagNormalizationHelper.Normalize(request.TagName);
        if (string.IsNullOrWhiteSpace(normalized))
            throw new ValidationException(nameof(request.TagName), "Tên thẻ sau khi chuẩn hóa không hợp lệ.");

        // Kiểm tra chống trùng lặp theo NormalizedName (BR-55)
        if (await _repository.ExistsNormalizedNameAsync(normalized, null, cancellationToken))
            throw new ConflictException($"Thẻ ngữ nghĩa với tên chuẩn hóa '{normalized}' đã tồn tại trong hệ thống.");

        // Chuẩn hóa và kiểm tra trạng thái thẻ hợp lệ
        var status = string.IsNullOrWhiteSpace(request.Status) ? "ACTIVE" : request.Status.Trim().ToUpperInvariant();
        if (status != "ACTIVE" && status != "PENDING" && status != "INACTIVE")
        {
            throw new ValidationException(nameof(request.Status), "Trạng thái thẻ chỉ có thể là ACTIVE, PENDING hoặc INACTIVE.");
        }

        // Khởi tạo entity SemanticTag và lưu vào cơ sở dữ liệu
        var entity = new SemanticTag
        {
            TagName = request.TagName.Trim(),
            NormalizedName = normalized,
            Description = request.Description?.Trim(),
            CreatedByUserId = request.CreatedByUserId,
            IsAiGenerated = request.IsAiGenerated,
            Status = status,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var saved = await _repository.AddAsync(entity, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return new SemanticTagDto
        {
            SemanticTagId = saved.SemanticTagId,
            TagName = saved.TagName,
            NormalizedName = saved.NormalizedName,
            Description = saved.Description,
            CreatedByUserId = saved.CreatedByUserId,
            IsAiGenerated = saved.IsAiGenerated,
            Status = saved.Status,
            UsageCount = 0,
            CreatedAt = saved.CreatedAt,
            UpdatedAt = saved.UpdatedAt
        };
    }
}
