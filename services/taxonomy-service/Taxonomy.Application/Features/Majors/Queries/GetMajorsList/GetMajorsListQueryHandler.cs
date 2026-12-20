using MediatR;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorsList;

// Handler xử lý truy vấn danh sách ngành học phân trang
public class GetMajorsListQueryHandler : IRequestHandler<GetMajorsListQuery, PagedResult<MajorDto>>
{
    private readonly IMajorRepository _majorRepository;

    public GetMajorsListQueryHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<PagedResult<MajorDto>> Handle(GetMajorsListQuery request, CancellationToken cancellationToken)
    {
        // Truy vấn danh sách ngành học phân trang theo bộ lọc
        var (items, totalCount) = await _majorRepository.GetPagedListAsync(
            request.PageNumber,
            request.PageSize,
            request.SearchTerm,
            request.IsActive,
            cancellationToken);

        // Ánh xạ danh sách entity sang MajorDto
        var dtos = items.Select(m => new MajorDto
        {
            MajorId = m.MajorId,
            MajorCode = m.MajorCode,
            MajorName = m.MajorName,
            Description = m.Description,
            IsActive = m.IsActive,
            CreatedAt = m.CreatedAt,
            UpdatedAt = m.UpdatedAt
        }).ToList();

        return PagedResult<MajorDto>.Create(dtos, totalCount, request.PageNumber, request.PageSize);
    }
}
