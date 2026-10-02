using MediatR;
using Taxonomy.Application.DTOs.Majors;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorById;

/// <summary>
/// Query to retrieve a Major's detailed information by primary key.
/// </summary>
public record GetMajorByIdQuery(long MajorId) : IRequest<MajorDetailDto>;
