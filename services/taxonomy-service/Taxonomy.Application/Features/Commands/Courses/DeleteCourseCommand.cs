using MediatR;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.Commands.Courses;

/// <summary>
/// Command: Xóa mềm (Deactivate) một môn học bằng cách gán IsActive = false.
/// </summary>
public record DeleteCourseCommand(
    long CourseId,
    long? AdminStaffId
) : IRequest<ApiResponse>;

public sealed class DeleteCourseCommandHandler : IRequestHandler<DeleteCourseCommand, ApiResponse>
{
    private readonly ICourseNodeRepository _repository;

    public DeleteCourseCommandHandler(ICourseNodeRepository repository)
    {
        _repository = repository;
    }

    public async Task<ApiResponse> Handle(DeleteCourseCommand request, CancellationToken cancellationToken)
    {
        if (request.CourseId <= 0)
            throw new ValidationException(nameof(request.CourseId), "ID môn học không hợp lệ.");

        var courseNode = await _repository.GetByIdAsync(request.CourseId, cancellationToken);
        if (courseNode == null)
            throw new NotFoundException(nameof(CourseNode), request.CourseId);

        // Đã xóa (deactivate) rồi thì thành công luôn (Idempotent)
        if (!courseNode.IsActive)
            return ApiResponse.Ok($"Môn học '{courseNode.CourseCode}' đã bị vô hiệu hóa trước đó.");

        // Chuyển sang Inactive thay vì hard-delete để giữ toàn vẹn khóa ngoại (Curriculum, Tags...)
        courseNode.IsActive = false;
        courseNode.UpdatedByStaffId = request.AdminStaffId;
        courseNode.UpdatedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(courseNode, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return ApiResponse.Ok($"Môn học '{courseNode.CourseCode}' đã được vô hiệu hóa thành công.");
    }
}
