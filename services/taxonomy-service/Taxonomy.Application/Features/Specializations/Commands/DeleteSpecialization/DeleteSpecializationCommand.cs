using MediatR;

namespace Taxonomy.Application.Features.Specializations.Commands.DeleteSpecialization;

// Lệnh xóa chuyên ngành theo ID
public record DeleteSpecializationCommand(
    long SpecializationId
) : IRequest<bool>;
