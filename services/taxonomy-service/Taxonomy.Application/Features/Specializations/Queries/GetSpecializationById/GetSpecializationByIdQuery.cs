using MediatR;
using Taxonomy.Application.DTOs.Specializations;

namespace Taxonomy.Application.Features.Specializations.Queries.GetSpecializationById;

// Truy vấn lấy thông tin chi tiết chuyên ngành theo ID
public record GetSpecializationByIdQuery(
    long SpecializationId
) : IRequest<SpecializationDetailDto>;
