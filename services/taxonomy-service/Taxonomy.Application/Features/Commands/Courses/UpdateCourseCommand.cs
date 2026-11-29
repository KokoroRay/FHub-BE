using System.Text.RegularExpressions;
using MediatR;
using Taxonomy.Application.DTOs.Courses;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.Commands.Courses;

// Command cập nhật thông tin môn học
public record UpdateCourseCommand(
    long CourseId,
    string CourseCode,
    string CourseName,
    string? Description,
    short? CreditCount,
    bool IsActive,
    long? AdminStaffId
) : IRequest<CourseDto>;

// Handler xử lý cập nhật thông tin môn học
public sealed class UpdateCourseCommandHandler : IRequestHandler<UpdateCourseCommand, CourseDto>
{
    private readonly ICourseNodeRepository _repository;

    public UpdateCourseCommandHandler(ICourseNodeRepository repository)
    {
        _repository = repository;
    }

    public async Task<CourseDto> Handle(UpdateCourseCommand request, CancellationToken cancellationToken)
    {
        // 1. Validate đầu vào
        if (request.CourseId <= 0)
            throw new ValidationException(nameof(request.CourseId), "ID môn học không hợp lệ.");

        if (string.IsNullOrWhiteSpace(request.CourseCode))
            throw new ValidationException(nameof(request.CourseCode), "Mã môn học không được để trống.");
            
        if (string.IsNullOrWhiteSpace(request.CourseName))
            throw new ValidationException(nameof(request.CourseName), "Tên môn học không được để trống.");

        var normalizedCode = request.CourseCode.Trim().ToUpperInvariant();
        var regex = new Regex(@"^[A-Z]{3}\d{3}[A-Z]?$");
        if (!regex.IsMatch(normalizedCode))
        {
            throw new ValidationException(
                nameof(request.CourseCode),
                "Mã môn học không hợp lệ. Phải bao gồm 3 chữ cái, 3 số và có thể có 1 chữ cái cuối (Ví dụ: SSL101 hoặc SSL101C).");
        }

        // 2. Tìm entity
        var courseNode = await _repository.GetByIdAsync(request.CourseId, cancellationToken);
        if (courseNode == null)
            throw new NotFoundException(nameof(CourseNode), request.CourseId);

        // 3. Nếu đổi mã môn học, kiểm tra trùng mã mới
        if (!courseNode.CourseCode.Equals(normalizedCode, StringComparison.OrdinalIgnoreCase))
        {
            if (await _repository.ExistsByCourseCodeAsync(normalizedCode, cancellationToken))
                throw new ConflictException($"Mã môn học '{normalizedCode}' đã được sử dụng bởi môn học khác.");
        }

        // 4. Cập nhật
        courseNode.CourseCode = normalizedCode;
        courseNode.CourseName = request.CourseName.Trim();
        courseNode.Description = request.Description?.Trim();
        courseNode.CreditCount = request.CreditCount;
        courseNode.IsActive = request.IsActive;
        courseNode.UpdatedByStaffId = request.AdminStaffId;
        courseNode.UpdatedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(courseNode, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        // 5. Trả về DTO
        return new CourseDto
        {
            CourseId = courseNode.CourseNodeId,
            CourseCode = courseNode.CourseCode,
            CourseName = courseNode.CourseName,
            Description = courseNode.Description,
            CreditCount = courseNode.CreditCount,
            IsActive = courseNode.IsActive,
            CreatedAt = courseNode.CreatedAt,
            UpdatedAt = courseNode.UpdatedAt
        };
    }
}
