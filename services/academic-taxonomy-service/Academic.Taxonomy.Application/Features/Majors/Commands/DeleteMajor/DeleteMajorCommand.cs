using MediatR;

namespace Academic.Taxonomy.Application.Features.Majors.Commands.DeleteMajor;

public record DeleteMajorCommand(int MajorId) : IRequest<bool>;
