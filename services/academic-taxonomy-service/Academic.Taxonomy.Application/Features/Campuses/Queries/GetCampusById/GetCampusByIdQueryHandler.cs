using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Exceptions;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Campuses.Queries.GetCampusById;

public class GetCampusByIdQueryHandler : IRequestHandler<GetCampusByIdQuery, CampusDto>
{
    private readonly ICampusRepository _campusRepository;
    private readonly IMapper _mapper;

    public GetCampusByIdQueryHandler(ICampusRepository campusRepository, IMapper mapper)
    {
        _campusRepository = campusRepository;
        _mapper = mapper;
    }

    /// <summary>
    /// Lấy thông tin chi tiết của 1 Campus dựa vào ID
    /// </summary>
    public async Task<CampusDto> Handle(GetCampusByIdQuery request, CancellationToken cancellationToken)
    {
        // 1. Truy vấn Campus từ DB
        var campus = await _campusRepository.GetByIdAsync(request.CampusId, cancellationToken);
        
        // 2. Nếu không có thì quăng lỗi 404
        if (campus == null)
        {
            throw new CampusNotFoundException(request.CampusId);
        }

        // 3. Map sang DTO và trả về
        return _mapper.Map<CampusDto>(campus);
    }
}
