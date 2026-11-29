using MediatR;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;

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

        // Xóa cơ sở và lưu thay đổi
        _campusRepository.Delete(campus);
        await _campusRepository.SaveChangesAsync(cancellationToken);

        return true;
    }
}
