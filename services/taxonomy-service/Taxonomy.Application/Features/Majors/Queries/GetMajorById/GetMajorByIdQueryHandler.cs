using MediatR;
using Taxonomy.Application.Common;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorById;

// Handler xử lý truy vấn chi tiết ngành học theo ID
public class GetMajorByIdQueryHandler : IRequestHandler<GetMajorByIdQuery, MajorDetailDto>
{
    private readonly IMajorRepository _majorRepository;

    public GetMajorByIdQueryHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<MajorDetailDto> Handle(GetMajorByIdQuery request, CancellationToken cancellationToken)
    {
        // Tải ngành học kèm cơ sở và khung chương trình liên kết
        var major = await _majorRepository.GetByIdWithRelationsAsync(request.MajorId, cancellationToken);
        if (major == null)
        {
            throw new NotFoundException(nameof(Major), request.MajorId);
        }

        // Dựng MajorDetailDto kèm lộ trình 9 học kỳ
        return MajorCurriculumRoadmapBuilder.BuildDetailDto(major);
    }
}
