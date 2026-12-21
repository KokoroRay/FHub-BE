using MediatR;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Campuses.Commands.DeleteCampus;

// Handler xử lý xóa cơ sở đào tạo theo ID
public class DeleteCampusCommandHandler : IRequestHandler<DeleteCampusCommand, bool>
{
    private readonly ICampusRepository _campusRepository;

    public DeleteCampusCommandHandler(ICampusRepository campusRepository)
    {
        _campusRepository = campusRepository;
    }

    public async Task<bool> Handle(DeleteCampusCommand request, CancellationToken cancellationToken)
    {
        // Tìm cơ sở cần xóa; báo lỗi nếu không tồn tại
        var campus = await _campusRepository.GetByIdAsync(request.CampusId, cancellationToken);
        if (campus == null)
        {
            throw new NotFoundException(nameof(Campus), request.CampusId);
        }

        // Chặn xóa nếu cơ sở đang có liên kết với ngành học
        var hasAssociations = await _campusRepository.HasLinkedAssociationsAsync(request.CampusId, cancellationToken);
        if (hasAssociations)
        {
            throw new ConflictException(
                $"Cannot delete Campus '{campus.CampusCode}' because it is linked to existing major records. " +
                "Please remove associated records first, or deactivate the campus instead.");
        }

        // Xóa cơ sở và lưu thay đổi
        _campusRepository.Delete(campus);
        await _campusRepository.SaveChangesAsync(cancellationToken);

        return true;
    }
}
