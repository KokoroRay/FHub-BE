using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
using Academic.Taxonomy.Domain.Exceptions;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Campuses.Commands.CreateCampus;

public class CreateCampusCommandHandler : IRequestHandler<CreateCampusCommand, CampusDto>
{
    private readonly ICampusRepository _campusRepository;
    private readonly IMapper _mapper;

    public CreateCampusCommandHandler(ICampusRepository campusRepository, IMapper mapper)
    {
        _campusRepository = campusRepository;
        _mapper = mapper;
    }

    /// <summary>
    /// Xử lý logic tạo mới một Campus (Cơ sở)
    /// </summary>
    public async Task<CampusDto> Handle(CreateCampusCommand request, CancellationToken cancellationToken)
    {
        // 1. Kiểm tra xem Campus với tên này đã tồn tại trong Database chưa
        var existingCampus = await _campusRepository.GetByNameAsync(request.CampusName.Trim(), cancellationToken);
        if (existingCampus != null)
        {
            // Nếu đã tồn tại, ném ra ngoại lệ (GlobalExceptionMiddleware sẽ bắt và trả về lỗi 409 Conflict)
            throw new CampusAlreadyExistsException(request.CampusName.Trim());
        }

        // 2. Tạo đối tượng Campus mới từ dữ liệu người dùng gửi lên
        var campus = new Campus
        {
            CampusName = request.CampusName.Trim()
        };

        // 3. Lưu vào Database
        await _campusRepository.AddAsync(campus, cancellationToken);
        
        // 4. Chuyển đổi (Map) đối tượng Campus thành DTO để trả về cho người dùng (ẩn đi các trường không cần thiết nếu có)
        return _mapper.Map<CampusDto>(campus);
    }
}
