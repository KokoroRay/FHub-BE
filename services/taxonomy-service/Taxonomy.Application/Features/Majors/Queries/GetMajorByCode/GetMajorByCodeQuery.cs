using MediatR;
using Taxonomy.Application.DTOs.Majors;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorByCode;

// Query lấy thông tin chi tiết ngành học theo mã ngành (vd: "SE", "IA")
public record GetMajorByCodeQuery(string MajorCode) : IRequest<MajorDetailDto>;
