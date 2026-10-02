using MediatR;

namespace Taxonomy.Application.Features.Majors.Commands.DeleteMajor;

/// <summary>
/// Command to delete a Major taxonomy entity.
/// Referential integrity is enforced: Majors with active campus or curriculum links cannot be deleted.
/// </summary>
public record DeleteMajorCommand(long MajorId) : IRequest<bool>;
