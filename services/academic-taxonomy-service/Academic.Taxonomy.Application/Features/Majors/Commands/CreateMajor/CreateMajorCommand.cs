using MediatR;
using Academic.Taxonomy.Application.DTOs;

namespace Academic.Taxonomy.Application.Features.Majors.Commands.CreateMajor;

public record CreateMajorCommand(CreateMajorDto Dto) : IRequest<MajorDto>;
