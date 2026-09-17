using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Exceptions;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;

public class UpdateCampusCommandHandler : IRequestHandler<UpdateCampusCommand, CampusDto>
{
    private readonly ICampusRepository _campusRepository;
    private readonly IMapper _mapper;

    public UpdateCampusCommandHandler(ICampusRepository campusRepository, IMapper mapper)
    {
        _campusRepository = campusRepository;
        _mapper = mapper;
    }

    /// <summary>
    /// Xử lý logic cập nhật thông tin một Campus đã có.
    /// Kiểm tra tồn tại, kiểm tra trùng CampusCode và CampusName với campus khác trước khi lưu.
    /// </summary>
    public async Task<CampusDto> Handle(UpdateCampusCommand request, CancellationToken cancellationToken)
    {
        // 1. Kiểm tra Campus với ID này có tồn tại trong DB không
        var campus = await _campusRepository.GetByIdAsync(request.CampusId, cancellationToken);
        if (campus == null)
        {
            // Campus không tồn tại → ném lỗi 404 Not Found
            throw new CampusNotFoundException(request.CampusId);
        }

        var trimmedCode = request.CampusCode.Trim().ToUpper();
        var trimmedName = request.CampusName.Trim();

        // 2. Kiểm tra CampusCode mới có trùng với một Campus KHÁC không
        var duplicateByCode = await _campusRepository.GetByCodeAsync(trimmedCode, cancellationToken);
        if (duplicateByCode != null && duplicateByCode.CampusId != request.CampusId)
        {
            // CampusCode đã được dùng bởi campus khác → 409 Conflict
            throw new CampusAlreadyExistsException(trimmedCode);
        }

        // 3. Kiểm tra CampusName mới có trùng với một Campus KHÁC không
        var duplicateByName = await _campusRepository.GetByNameAsync(trimmedName, cancellationToken);
        if (duplicateByName != null && duplicateByName.CampusId != request.CampusId)
        {
            // CampusName đã được dùng bởi campus khác → 409 Conflict
            throw new CampusAlreadyExistsException(trimmedName);
        }

        // 4. Cập nhật các trường dữ liệu của entity
        campus.CampusCode = trimmedCode;
        campus.CampusName = trimmedName;
        campus.Address = request.Address?.Trim();
        campus.IsActive = request.IsActive;
        campus.UpdatedAt = DateTime.UtcNow;

        // 5. Lưu thay đổi xuống Database
        await _campusRepository.UpdateAsync(campus, cancellationToken);

        // 6. Chuyển đổi Entity → DTO và trả về
        return _mapper.Map<CampusDto>(campus);
    }
}
