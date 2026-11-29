using MediatR;
using Taxonomy.Application.DTOs.Majors;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorById;

// Query lấy thông tin chi tiết ngành học theo MajorId
public record GetMajorByIdQuery(long MajorId) : IRequest<MajorDetailDto>;
