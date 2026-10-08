using System.Text.RegularExpressions;
using MediatR;
using Taxonomy.Application.DTOs.Courses;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.Commands.Courses;

/// <summary>
/// Command: Admin tạo môn học mới.
/// Yêu cầu mã môn học tuân thủ regex: 3 chữ cái + 3 số + có thể thêm 1 chữ cái cuối (Ví dụ: SSL101c).
/// </summary>
public record CreateCourseCommand(
    string CourseCode,
    string CourseName,
    string? Description,
    short? CreditCount,
    long? AdminStaffId
) : IRequest<CourseDto>;

public sealed class CreateCourseCommandHandler : IRequestHandler<CreateCourseCommand, CourseDto>
{
    private readonly ICourseNodeRepository _repository;

    public CreateCourseCommandHandler(ICourseNodeRepository repository)
    {
        _repository = repository;
    }

    public async Task<CourseDto> Handle(CreateCourseCommand request, CancellationToken cancellationToken)
    {
        // 1. Validate
        if (string.IsNullOrWhiteSpace(request.CourseCode))
            throw new ValidationException(nameof(request.CourseCode), "Mã môn học không được để trống.");
            
        if (string.IsNullOrWhiteSpace(request.CourseName))
            throw new ValidationException(nameof(request.CourseName), "Tên môn học không được để trống.");

        var normalizedCode = request.CourseCode.Trim().ToUpperInvariant();
        
        // Regex: 3 chữ cái, 3 số, và có thể có 1 chữ cái ở cuối
        var regex = new Regex(@"^[A-Z]{3}\d{3}[A-Z]?$");
        if (!regex.IsMatch(normalizedCode))
        {
            throw new ValidationException(
                nameof(request.CourseCode),
                "Mã môn học không hợp lệ. Phải bao gồm 3 chữ cái, 3 số và có thể có 1 chữ cái cuối (Ví dụ: SSL101 hoặc SSL101C).");
        }

        // 2. Kiểm tra trùng lặp
        if (await _repository.ExistsByCourseCodeAsync(normalizedCode, cancellationToken))
            throw new ConflictException($"Mã môn học '{normalizedCode}' đã tồn tại trong hệ thống.");

        // 3. Mapping sang Entity
        var courseNode = new CourseNode
        {
            CourseCode = normalizedCode,
            CourseName = request.CourseName.Trim(),
            Description = request.Description?.Trim(),
            CreditCount = request.CreditCount,
            IsActive = true,
            CreatedByStaffId = request.AdminStaffId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // 4. Lưu vào Database
        var savedEntity = await _repository.AddAsync(courseNode, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        // 5. Trả về DTO
        return new CourseDto
        {
            CourseId = savedEntity.CourseNodeId,
            CourseCode = savedEntity.CourseCode,
            CourseName = savedEntity.CourseName,
            Description = savedEntity.Description,
            CreditCount = savedEntity.CreditCount,
            IsActive = savedEntity.IsActive,
            CreatedAt = savedEntity.CreatedAt,
            UpdatedAt = savedEntity.UpdatedAt
        };
    }
}
