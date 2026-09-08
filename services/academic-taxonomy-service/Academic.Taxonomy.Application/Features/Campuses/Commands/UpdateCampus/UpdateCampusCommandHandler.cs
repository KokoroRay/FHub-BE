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
    /// Xử lý logic cập nhật thông tin một Campus đã có
    /// </summary>
    public async Task<CampusDto> Handle(UpdateCampusCommand request, CancellationToken cancellationToken)
    {
        // 1. Kiểm tra xem Campus với ID này có tồn tại trong DB không
        var campus = await _campusRepository.GetByIdAsync(request.CampusId, cancellationToken);
        if (campus == null)
        {
            // Nếu không tìm thấy, ném ra ngoại lệ (trả về lỗi 404 Not Found)
            throw new CampusNotFoundException(request.CampusId);
        }

        var trimmedName = request.CampusName.Trim();
        
        // 2. Kiểm tra xem tên mới muốn đổi có bị trùng với một Campus KHÁC đang có trong DB không
        var duplicate = await _campusRepository.GetByNameAsync(trimmedName, cancellationToken);
        if (duplicate != null && duplicate.CampusId != request.CampusId)
        {
            // Nếu trùng tên với Campus khác, báo lỗi (409 Conflict)
            throw new CampusAlreadyExistsException(trimmedName);
        }

        // 3. Cập nhật tên mới vào thực thể (Entity)
        campus.CampusName = trimmedName;
        
        // 4. Lưu thay đổi xuống Database
        await _campusRepository.UpdateAsync(campus, cancellationToken);

        // 5. Chuyển đổi và trả về DTO
        return _mapper.Map<CampusDto>(campus);
    }
}
