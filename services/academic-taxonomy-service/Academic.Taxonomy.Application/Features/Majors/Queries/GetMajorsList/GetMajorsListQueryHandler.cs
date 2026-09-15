using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Interfaces;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Majors.Queries.GetMajorsList;

public class GetMajorsListQueryHandler : IRequestHandler<GetMajorsListQuery, IEnumerable<MajorDto>>
{
    private readonly IMajorRepository _majorRepository;

    public GetMajorsListQueryHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<IEnumerable<MajorDto>> Handle(GetMajorsListQuery request, CancellationToken cancellationToken)
    {
        var majors = await _majorRepository.GetAllAsync(request.SearchTerm, cancellationToken);
        
        return majors.Select(m => {
            var firstCampus = m.CampusMajors.FirstOrDefault()?.Campus;
            return new MajorDto
            {
                MajorId = m.MajorId,
                MajorCode = m.MajorCode,
                MajorName = m.MajorName,
                Description = m.Description,
                IsActive = m.IsActive,
                CampusId = firstCampus?.CampusId ?? m.CampusMajors.FirstOrDefault()?.CampusId ?? 0,
                CampusName = firstCampus?.CampusName
            };
        });
    }
}
