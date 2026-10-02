using MediatR;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorById;

public class GetMajorByIdQueryHandler : IRequestHandler<GetMajorByIdQuery, MajorDetailDto>
{
    private readonly IMajorRepository _majorRepository;

    public GetMajorByIdQueryHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<MajorDetailDto> Handle(GetMajorByIdQuery request, CancellationToken cancellationToken)
    {
        var major = await _majorRepository.GetByIdWithRelationsAsync(request.MajorId, cancellationToken);
        if (major == null)
        {
            throw new NotFoundException(nameof(Major), request.MajorId);
        }

        var campusSummaries = major.CampusMajors?
            .Where(cm => cm.Campus != null)
            .Select(cm => new MajorCampusSummaryDto
            {
                CampusId = cm.CampusId,
                CampusCode = cm.Campus!.CampusCode,
                CampusName = cm.Campus.CampusName,
                City = cm.Campus.City,
                IsActive = cm.IsActive && cm.Campus.IsActive
            })
            .ToList() ?? new List<MajorCampusSummaryDto>();

        var curriculumSummaries = major.Curricula?
            .Select(c => new MajorCurriculumSummaryDto
            {
                CurriculumId = c.CurriculumId,
                CurriculumCode = c.CurriculumCode,
                CurriculumName = c.CurriculumName,
                IsActive = c.IsActive
            })
            .ToList() ?? new List<MajorCurriculumSummaryDto>();

        return new MajorDetailDto
        {
            MajorId = major.MajorId,
            MajorCode = major.MajorCode,
            MajorName = major.MajorName,
            Description = major.Description,
            IsActive = major.IsActive,
            CreatedAt = major.CreatedAt,
            UpdatedAt = major.UpdatedAt,
            LinkedCampusesCount = campusSummaries.Count,
            LinkedCurriculaCount = curriculumSummaries.Count,
            Campuses = campusSummaries,
            Curricula = curriculumSummaries
        };
    }
}
