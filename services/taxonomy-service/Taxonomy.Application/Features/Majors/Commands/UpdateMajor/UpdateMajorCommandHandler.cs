using MediatR;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Majors.Commands.UpdateMajor;

// Handler xử lý cập nhật thông tin ngành học
public class UpdateMajorCommandHandler : IRequestHandler<UpdateMajorCommand, MajorDto>
{
    private readonly IMajorRepository _majorRepository;

    public UpdateMajorCommandHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<MajorDto> Handle(UpdateMajorCommand request, CancellationToken cancellationToken)
    {
        // Tìm ngành học cần cập nhật; báo lỗi nếu không tồn tại
        var major = await _majorRepository.GetByIdAsync(request.MajorId, cancellationToken);
        if (major == null)
        {
            throw new NotFoundException(nameof(Major), request.MajorId);
        }

        // Cập nhật tên, mô tả, trạng thái hoạt động và lưu xuống cơ sở dữ liệu
        major.MajorName = request.MajorName.Trim();
        major.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        major.IsActive = request.IsActive;
        major.UpdatedAt = DateTime.UtcNow;

        _majorRepository.Update(major);
        await _majorRepository.SaveChangesAsync(cancellationToken);

        return new MajorDto
        {
            MajorId = major.MajorId,
            MajorCode = major.MajorCode,
            MajorName = major.MajorName,
            Description = major.Description,
            IsActive = major.IsActive,
            CreatedAt = major.CreatedAt,
            UpdatedAt = major.UpdatedAt
        };
    }
}
