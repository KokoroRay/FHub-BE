using MediatR;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Majors.Commands.DeleteMajor;

// Handler xử lý xóa ngành học sau khi kiểm tra ràng buộc toàn vẹn tham chiếu
public class DeleteMajorCommandHandler : IRequestHandler<DeleteMajorCommand, bool>
{
    private readonly IMajorRepository _majorRepository;

    public DeleteMajorCommandHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<bool> Handle(DeleteMajorCommand request, CancellationToken cancellationToken)
    {
        // Tìm ngành học cần xóa; ném NotFoundException nếu không tồn tại
        var major = await _majorRepository.GetByIdAsync(request.MajorId, cancellationToken);
        if (major == null)
        {
            throw new NotFoundException(nameof(Major), request.MajorId);
        }

        // Chặn xóa nếu ngành đang có liên kết với cơ sở đào tạo hoặc khung chương trình
        var hasAssociations = await _majorRepository.HasLinkedAssociationsAsync(request.MajorId, cancellationToken);
        if (hasAssociations)
        {
            throw new ConflictException(
                $"Cannot delete Major '{major.MajorCode}' because it is linked to existing campus or curriculum records. " +
                "Please remove or reassign associated records first, or deactivate the major instead.");
        }

        // Xóa ngành học và lưu thay đổi
        _majorRepository.Delete(major);
        await _majorRepository.SaveChangesAsync(cancellationToken);

        return true;
    }
}
