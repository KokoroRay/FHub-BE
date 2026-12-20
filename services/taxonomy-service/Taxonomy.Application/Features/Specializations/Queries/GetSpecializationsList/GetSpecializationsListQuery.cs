using MediatR;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Specializations;

namespace Taxonomy.Application.Features.Specializations.Queries.GetSpecializationsList;

// Truy vấn lấy danh sách chuyên ngành có phân trang và bộ lọc
public record GetSpecializationsListQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? SearchTerm = null,
    long? MajorId = null,
    bool? IsActive = null
) : IRequest<PagedResult<SpecializationDto>>;
