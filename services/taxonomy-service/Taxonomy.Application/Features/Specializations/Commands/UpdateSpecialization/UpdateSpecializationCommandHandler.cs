using MediatR;
using Taxonomy.Application.DTOs.Specializations;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Specializations.Commands.UpdateSpecialization;

// Xử lý lệnh cập nhật chuyên ngành
public class UpdateSpecializationCommandHandler : IRequestHandler<UpdateSpecializationCommand, SpecializationDto>
{
    private readonly ISpecializationRepository _specializationRepository;

    public UpdateSpecializationCommandHandler(ISpecializationRepository specializationRepository)
    {
        _specializationRepository = specializationRepository;
    }

    public async Task<SpecializationDto> Handle(UpdateSpecializationCommand request, CancellationToken cancellationToken)
    {
        // Tìm chuyên ngành kèm thông tin liên quan, báo lỗi nếu không tồn tại
        var specialization = await _specializationRepository.GetByIdWithRelationsAsync(request.SpecializationId, cancellationToken);
        if (specialization == null)
        {
            throw new NotFoundException(nameof(Specialization), request.SpecializationId);
        }

        // Cập nhật các trường thông tin mới cho chuyên ngành
        specialization.SpecializationName = request.SpecializationName.Trim();
        specialization.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        specialization.IsActive = request.IsActive;
        specialization.UpdatedByStaffId = request.AdminStaffId;
        specialization.UpdatedAt = DateTime.UtcNow;

        // Lưu thay đổi vào cơ sở dữ liệu
        _specializationRepository.Update(specialization);
        await _specializationRepository.SaveChangesAsync(cancellationToken);

        // Chuyển đổi sang DTO để trả về kết quả
        return new SpecializationDto
        {
            SpecializationId = specialization.SpecializationId,
            MajorId = specialization.MajorId,
            MajorCode = specialization.Major?.MajorCode ?? string.Empty,
            MajorName = specialization.Major?.MajorName ?? string.Empty,
            SpecializationCode = specialization.SpecializationCode,
            SpecializationName = specialization.SpecializationName,
            Description = specialization.Description,
            IsActive = specialization.IsActive,
            CurriculaCount = specialization.Curricula?.Count ?? 0,
            CreatedByStaffId = specialization.CreatedByStaffId,
            UpdatedByStaffId = specialization.UpdatedByStaffId,
            CreatedAt = specialization.CreatedAt,
            UpdatedAt = specialization.UpdatedAt
        };
    }
}
