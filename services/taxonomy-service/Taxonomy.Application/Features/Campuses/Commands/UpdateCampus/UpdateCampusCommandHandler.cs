using MediatR;
using Taxonomy.Application.DTOs.Campuses;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;

// Handler xử lý cập nhật thông tin cơ sở đào tạo
public class UpdateCampusCommandHandler : IRequestHandler<UpdateCampusCommand, CampusDto>
{
    private readonly ICampusRepository _campusRepository;

    public UpdateCampusCommandHandler(ICampusRepository campusRepository)
    {
        _campusRepository = campusRepository;
    }

    public async Task<CampusDto> Handle(UpdateCampusCommand request, CancellationToken cancellationToken)
    {
        // Tìm cơ sở cần cập nhật; báo lỗi nếu không tồn tại
        var campus = await _campusRepository.GetByIdAsync(request.CampusId, cancellationToken);
        if (campus == null)
        {
            throw new NotFoundException(nameof(Campus), request.CampusId);
        }

        // Kiểm tra mã cơ sở mới không bị trùng với cơ sở khác
        var codeExists = await _campusRepository.ExistsCodeAsync(request.CampusCode, request.CampusId, cancellationToken);
        if (codeExists)
        {
            throw new ConflictException($"Campus code '{request.CampusCode}' is already in use by another campus.");
        }

        // Cập nhật các trường thông tin và chuẩn hóa chuỗi
        campus.CampusCode = request.CampusCode.Trim().ToUpperInvariant();
        campus.CampusName = request.CampusName.Trim();
        campus.Address = request.Address?.Trim();
        campus.City = request.City.Trim();
        campus.Description = request.Description?.Trim();
        campus.IsActive = request.IsActive;
        campus.UpdatedAt = DateTime.UtcNow;

        _campusRepository.Update(campus);
        await _campusRepository.SaveChangesAsync(cancellationToken);

        return new CampusDto
        {
            CampusId = campus.CampusId,
            CampusCode = campus.CampusCode,
            CampusName = campus.CampusName,
            Address = campus.Address,
            City = campus.City,
            Description = campus.Description,
            IsActive = campus.IsActive,
            CreatedAt = campus.CreatedAt,
            UpdatedAt = campus.UpdatedAt
        };
    }
}
