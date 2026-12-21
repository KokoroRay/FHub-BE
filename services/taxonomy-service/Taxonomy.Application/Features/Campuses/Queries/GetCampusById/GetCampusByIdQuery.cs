using MediatR;
using Taxonomy.Application.DTOs.Campuses;

namespace Taxonomy.Application.Features.Campuses.Queries.GetCampusById;

// Query lấy thông tin chi tiết một cơ sở đào tạo theo CampusId
public record GetCampusByIdQuery(long CampusId) : IRequest<CampusDto>;
