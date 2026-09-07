using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Interfaces;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Campuses.Queries.GetCampusesList;

public class GetCampusesListQueryHandler : IRequestHandler<GetCampusesListQuery, IEnumerable<CampusDto>>
{
    private readonly ICampusRepository _campusRepository;
    private readonly IMapper _mapper;

    public GetCampusesListQueryHandler(ICampusRepository campusRepository, IMapper mapper)
    {
        _campusRepository = campusRepository;
        _mapper = mapper;
    }

    /// <summary>
    /// Lấy danh sách toàn bộ Campus (hỗ trợ tìm kiếm theo tên)
    /// </summary>
    public async Task<IEnumerable<CampusDto>> Handle(GetCampusesListQuery request, CancellationToken cancellationToken)
    {
        // 1. Lấy danh sách Campus từ Repository (nếu có SearchTerm thì nó sẽ tự filter)
        var campuses = await _campusRepository.GetAllAsync(request.SearchTerm, cancellationToken);
        
        // 2. Chuyển đổi danh sách Entity sang danh sách DTO để trả về qua API
        return _mapper.Map<IEnumerable<CampusDto>>(campuses);
    }
}
