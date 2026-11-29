using MediatR;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.SemanticTags.Commands.DeleteSemanticTag;

// Command xóa mềm (vô hiệu hóa) thẻ ngữ nghĩa theo ID
public record DeleteSemanticTagCommand(
    long SemanticTagId,
    long? DeletedByUserId
) : IRequest<ApiResponse>;

// Handler xử lý vô hiệu hóa thẻ ngữ nghĩa
public sealed class DeleteSemanticTagCommandHandler : IRequestHandler<DeleteSemanticTagCommand, ApiResponse>
{
    private readonly ISemanticTagRepository _repository;

    public DeleteSemanticTagCommandHandler(ISemanticTagRepository repository)
    {
        _repository = repository;
    }

    public async Task<ApiResponse> Handle(DeleteSemanticTagCommand request, CancellationToken cancellationToken)
    {
        // Kiểm tra ID hợp lệ và tìm thẻ cần vô hiệu hóa
        if (request.SemanticTagId <= 0)
            throw new ValidationException(nameof(request.SemanticTagId), "ID thẻ ngữ nghĩa không hợp lệ.");

        var tag = await _repository.GetByIdAsync(request.SemanticTagId, cancellationToken);
        if (tag == null)
            throw new NotFoundException(nameof(SemanticTag), request.SemanticTagId);

        // Nếu đã ở trạng thái INACTIVE thì trả về thành công ngay (idempotent)
        if (tag.Status == "INACTIVE")
            return ApiResponse.Ok($"Thẻ ngữ nghĩa '{tag.TagName}' đã ở trạng thái vô hiệu hóa trước đó.");

        // Xóa mềm: chuyển Status = INACTIVE để bảo toàn toàn vẹn dữ liệu
        tag.Status = "INACTIVE";
        tag.UpdatedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(tag, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return ApiResponse.Ok($"Thẻ ngữ nghĩa '{tag.TagName}' đã được vô hiệu hóa thành công.");
    }
}
