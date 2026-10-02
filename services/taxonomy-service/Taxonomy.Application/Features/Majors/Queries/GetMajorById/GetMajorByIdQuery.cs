using MediatR;
using Taxonomy.Application.DTOs;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorById;

public record GetMajorByIdQuery(long MajorId) : IRequest<MajorDto>;
