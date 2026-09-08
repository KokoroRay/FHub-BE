using System.Threading;
using System.Threading.Tasks;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Exceptions;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Campuses.Commands.DeleteCampus;

public class DeleteCampusCommandHandler : IRequestHandler<DeleteCampusCommand, bool>
{
    private readonly ICampusRepository _campusRepository;

    public DeleteCampusCommandHandler(ICampusRepository campusRepository)
    {
        _campusRepository = campusRepository;
    }

    /// <summary>
    /// Xử lý logic xóa một Campus
    /// </summary>
    public async Task<bool> Handle(DeleteCampusCommand request, CancellationToken cancellationToken)
    {
        // 1. Kiểm tra xem Campus có tồn tại hay không
        var campus = await _campusRepository.GetByIdAsync(request.CampusId, cancellationToken);
        if (campus == null)
        {
            // Báo lỗi 404 nếu không tìm thấy
            throw new CampusNotFoundException(request.CampusId);
        }

        // 2. Kiểm tra xem Campus này có đang được sử dụng ở đâu đó không (ví dụ: đang có sinh viên, hoặc đang liên kết với Major)
        var inUse = await _campusRepository.IsInUseAsync(request.CampusId, cancellationToken);
        if (inUse)
        {
            // Báo lỗi 409 Conflict nếu Campus đang có dữ liệu ràng buộc, không thể xóa
            throw new CampusInUseException(request.CampusId);
        }

        // 3. Thực hiện xóa khỏi Database
        await _campusRepository.DeleteAsync(campus, cancellationToken);
        return true;
    }
}
