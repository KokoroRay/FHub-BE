using MediatR;
using Taxonomy.Application.DTOs.Campuses;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Campuses.Queries.GetCampusById;

// Handler xử lý truy vấn thông tin cơ sở đào tạo theo ID
public class GetCampusByIdQueryHandler : IRequestHandler<GetCampusByIdQuery, CampusDto>
{
    private readonly ICampusRepository _campusRepository;

    public GetCampusByIdQueryHandler(ICampusRepository campusRepository)
    {
        _campusRepository = campusRepository;
    }

    public async Task<CampusDto> Handle(GetCampusByIdQuery request, CancellationToken cancellationToken)
    {
        // Tìm cơ sở theo ID; ném NotFoundException nếu không tồn tại
        var campus = await _campusRepository.GetByIdAsync(request.CampusId, cancellationToken);
        if (campus == null)
        {
            throw new NotFoundException(nameof(Campus), request.CampusId);
        }

        // Ánh xạ entity Campus sang CampusDto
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
