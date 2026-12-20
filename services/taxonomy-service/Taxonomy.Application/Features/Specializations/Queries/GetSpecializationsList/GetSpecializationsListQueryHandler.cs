using MediatR;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Specializations;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Specializations.Queries.GetSpecializationsList;

// Xử lý truy vấn lấy danh sách chuyên ngành có phân trang
public class GetSpecializationsListQueryHandler : IRequestHandler<GetSpecializationsListQuery, PagedResult<SpecializationDto>>
{
    private readonly ISpecializationRepository _specializationRepository;

    public GetSpecializationsListQueryHandler(ISpecializationRepository specializationRepository)
    {
        _specializationRepository = specializationRepository;
    }

    public async Task<PagedResult<SpecializationDto>> Handle(GetSpecializationsListQuery request, CancellationToken cancellationToken)
    {
        // Truy vấn danh sách chuyên ngành và tổng số bản ghi theo điều kiện lọc, phân trang
        var (items, totalCount) = await _specializationRepository.GetPagedListAsync(
            request.PageNumber,
            request.PageSize,
            request.SearchTerm,
            request.MajorId,
            request.IsActive,
            cancellationToken);

        // Chuyển đổi từng thực thể chuyên ngành sang DTO
        var dtos = items.Select(s => new SpecializationDto
        {
            SpecializationId = s.SpecializationId,
            MajorId = s.MajorId,
            MajorCode = s.Major?.MajorCode ?? string.Empty,
            MajorName = s.Major?.MajorName ?? string.Empty,
            SpecializationCode = s.SpecializationCode,
            SpecializationName = s.SpecializationName,
            Description = s.Description,
            IsActive = s.IsActive,
            CurriculaCount = s.Curricula?.Count ?? 0,
            CreatedByStaffId = s.CreatedByStaffId,
            UpdatedByStaffId = s.UpdatedByStaffId,
            CreatedAt = s.CreatedAt,
            UpdatedAt = s.UpdatedAt
        }).ToList();

        // Đóng gói kết quả phân trang trả về
        return PagedResult<SpecializationDto>.Create(dtos, totalCount, request.PageNumber, request.PageSize);
    }
}
