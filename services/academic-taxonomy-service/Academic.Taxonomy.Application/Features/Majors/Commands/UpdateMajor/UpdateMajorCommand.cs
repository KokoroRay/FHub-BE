using MediatR;
using Academic.Taxonomy.Application.DTOs;

namespace Academic.Taxonomy.Application.Features.Majors.Commands.UpdateMajor;

public record UpdateMajorCommand(int MajorId, UpdateMajorDto Dto) : IRequest<MajorDto>;
