using MediatR;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Specializations.Commands.DeleteSpecialization;

// Xử lý lệnh xóa chuyên ngành
public class DeleteSpecializationCommandHandler : IRequestHandler<DeleteSpecializationCommand, bool>
{
    private readonly ISpecializationRepository _specializationRepository;

    public DeleteSpecializationCommandHandler(ISpecializationRepository specializationRepository)
    {
        _specializationRepository = specializationRepository;
    }

    public async Task<bool> Handle(DeleteSpecializationCommand request, CancellationToken cancellationToken)
    {
        // Tìm chuyên ngành theo ID, nếu không tồn tại thì báo lỗi NotFound
        var specialization = await _specializationRepository.GetByIdAsync(request.SpecializationId, cancellationToken);
        if (specialization == null)
        {
            throw new NotFoundException(nameof(Specialization), request.SpecializationId);
        }

        // Kiểm tra chuyên ngành có đang liên kết với chương trình khung (Curriculum) nào không
        var hasCurricula = await _specializationRepository.HasLinkedCurriculaAsync(request.SpecializationId, cancellationToken);
        if (hasCurricula)
        {
            throw new ConflictException(
                $"Cannot delete Specialization '{specialization.SpecializationCode}' because it is linked to existing curricula records. " +
                "Please remove or reassign associated curricula first, or deactivate the specialization instead.");
        }

        // Xóa chuyên ngành và lưu thay đổi vào cơ sở dữ liệu
        _specializationRepository.Delete(specialization);
        await _specializationRepository.SaveChangesAsync(cancellationToken);

        return true;
    }
}
