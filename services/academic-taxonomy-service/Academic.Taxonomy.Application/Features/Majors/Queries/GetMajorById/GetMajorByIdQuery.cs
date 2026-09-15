using Academic.Taxonomy.Application.DTOs;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Majors.Queries.GetMajorById;

public record GetMajorByIdQuery(int MajorId) : IRequest<MajorDto>;
