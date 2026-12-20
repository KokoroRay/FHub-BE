using MediatR;
using Taxonomy.Application.DTOs.Specializations;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Specializations.Queries.GetSpecializationById;

// Xử lý truy vấn lấy chi tiết chuyên ngành theo ID
public class GetSpecializationByIdQueryHandler : IRequestHandler<GetSpecializationByIdQuery, SpecializationDetailDto>
{
    private readonly ISpecializationRepository _specializationRepository;

    public GetSpecializationByIdQueryHandler(ISpecializationRepository specializationRepository)
    {
        _specializationRepository = specializationRepository;
    }

    public async Task<SpecializationDetailDto> Handle(GetSpecializationByIdQuery request, CancellationToken cancellationToken)
    {
        // Tìm chuyên ngành kèm ngành học và danh sách chương trình khung liên quan
        var specialization = await _specializationRepository.GetByIdWithRelationsAsync(request.SpecializationId, cancellationToken);
        if (specialization == null)
        {
            throw new NotFoundException(nameof(Specialization), request.SpecializationId);
        }

        // Chuyển đổi danh sách chương trình khung thuộc chuyên ngành sang DTO
        var curriculaDtos = (specialization.Curricula ?? new List<Curriculum>())
            .Select(c => new SpecializationCurriculumDto
            {
                CurriculumId = c.CurriculumId,
                CurriculumCode = c.CurriculumCode,
                CurriculumName = c.CurriculumName,
                Description = c.Description,
                EffectiveFromYear = c.EffectiveFromYear,
                EffectiveToYear = c.EffectiveToYear,
                IsActive = c.IsActive,
                TotalCourses = c.CurriculumCourses?.Count ?? 0
            }).ToList();

        // Chuyển đổi thông tin chi tiết chuyên ngành sang DTO để trả về
        return new SpecializationDetailDto
        {
            SpecializationId = specialization.SpecializationId,
            MajorId = specialization.MajorId,
            MajorCode = specialization.Major?.MajorCode ?? string.Empty,
            MajorName = specialization.Major?.MajorName ?? string.Empty,
            SpecializationCode = specialization.SpecializationCode,
            SpecializationName = specialization.SpecializationName,
            Description = specialization.Description,
            IsActive = specialization.IsActive,
            CurriculaCount = curriculaDtos.Count,
            CreatedByStaffId = specialization.CreatedByStaffId,
            UpdatedByStaffId = specialization.UpdatedByStaffId,
            CreatedAt = specialization.CreatedAt,
            UpdatedAt = specialization.UpdatedAt,
            Curricula = curriculaDtos
        };
    }
}
