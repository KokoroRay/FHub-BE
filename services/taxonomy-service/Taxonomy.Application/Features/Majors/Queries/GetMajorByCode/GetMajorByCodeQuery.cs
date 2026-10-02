using MediatR;
using Taxonomy.Application.DTOs.Majors;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorByCode;

/// <summary>
/// Query to retrieve a Major's detailed information by major code (e.g. "SE", "IA").
/// </summary>
public record GetMajorByCodeQuery(string MajorCode) : IRequest<MajorDetailDto>;
