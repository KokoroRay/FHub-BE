using MediatR;

namespace Taxonomy.Application.Features.Majors.Commands.DeleteMajor;

public record DeleteMajorCommand(long MajorId) : IRequest;
