using MediatR;
using Taxonomy.Application.DTOs.Specializations;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Specializations.Commands.CreateSpecialization;

// Xử lý lệnh tạo mới chuyên ngành
public class CreateSpecializationCommandHandler : IRequestHandler<CreateSpecializationCommand, SpecializationDto>
{
    private readonly ISpecializationRepository _specializationRepository;
    private readonly IMajorRepository _majorRepository;

    public CreateSpecializationCommandHandler(
        ISpecializationRepository specializationRepository,
        IMajorRepository majorRepository)
    {
        _specializationRepository = specializationRepository;
        _majorRepository = majorRepository;
    }

    public async Task<SpecializationDto> Handle(CreateSpecializationCommand request, CancellationToken cancellationToken)
    {
        // Kiểm tra ngành học (Major) cha có tồn tại trong hệ thống không
        var major = await _majorRepository.GetByIdAsync(request.MajorId, cancellationToken);
        if (major == null)
        {
            throw new NotFoundException(nameof(Major), request.MajorId);
        }

        // Chuẩn hóa mã chuyên ngành (cắt khoảng trắng, viết hoa)
        var normalizedCode = request.SpecializationCode.Trim().ToUpperInvariant();

        // Kiểm tra trùng mã chuyên ngành trong cùng ngành học
        var exists = await _specializationRepository.ExistsCodeAsync(request.MajorId, normalizedCode, null, cancellationToken);
        if (exists)
        {
            throw new ConflictException($"Specialization with code '{normalizedCode}' already exists in major '{major.MajorCode}'.");
        }

        // Khởi tạo thực thể chuyên ngành mới
        var specialization = new Specialization
        {
            MajorId = request.MajorId,
            SpecializationCode = normalizedCode,
            SpecializationName = request.SpecializationName.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            IsActive = request.IsActive,
            CreatedByStaffId = request.AdminStaffId,
            UpdatedByStaffId = request.AdminStaffId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // Lưu chuyên ngành mới vào cơ sở dữ liệu
        await _specializationRepository.AddAsync(specialization, cancellationToken);
        await _specializationRepository.SaveChangesAsync(cancellationToken);

        // Chuyển đổi sang DTO để trả về kết quả
        return new SpecializationDto
        {
            SpecializationId = specialization.SpecializationId,
            MajorId = major.MajorId,
            MajorCode = major.MajorCode,
            MajorName = major.MajorName,
            SpecializationCode = specialization.SpecializationCode,
            SpecializationName = specialization.SpecializationName,
            Description = specialization.Description,
            IsActive = specialization.IsActive,
            CurriculaCount = 0,
            CreatedByStaffId = specialization.CreatedByStaffId,
            UpdatedByStaffId = specialization.UpdatedByStaffId,
            CreatedAt = specialization.CreatedAt,
            UpdatedAt = specialization.UpdatedAt
        };
    }
}
