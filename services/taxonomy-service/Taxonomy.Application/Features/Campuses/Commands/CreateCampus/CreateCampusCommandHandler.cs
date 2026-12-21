using MediatR;
using Taxonomy.Application.DTOs.Campuses;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Campuses.Commands.CreateCampus;

// Handler xử lý tạo mới cơ sở đào tạo
public class CreateCampusCommandHandler : IRequestHandler<CreateCampusCommand, CampusDto>
{
    private readonly ICampusRepository _campusRepository;

    public CreateCampusCommandHandler(ICampusRepository campusRepository)
    {
        _campusRepository = campusRepository;
    }

    public async Task<CampusDto> Handle(CreateCampusCommand request, CancellationToken cancellationToken)
    {
        // Kiểm tra trùng mã cơ sở trước khi tạo mới
        var exists = await _campusRepository.ExistsCodeAsync(request.CampusCode, null, cancellationToken);
        if (exists)
        {
            throw new ConflictException($"Campus with code '{request.CampusCode}' already exists.");
        }

        // Khởi tạo entity Campus và chuẩn hóa dữ liệu đầu vào
        var campus = new Campus
        {
            CampusCode = request.CampusCode.Trim().ToUpperInvariant(),
            CampusName = request.CampusName.Trim(),
            Address = request.Address?.Trim(),
            City = request.City.Trim(),
            Description = request.Description?.Trim(),
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // Lưu cơ sở mới vào cơ sở dữ liệu
        await _campusRepository.AddAsync(campus, cancellationToken);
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
